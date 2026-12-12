using DATN_BE.Modules.ProjectManagement.Application.Queries.GetProjectBacklog;
using DATN_BE.Modules.ProjectManagement.Application.Queries.GetProjectProductivity;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Infrastructure.Persistence;
using DATN_BE.Shared.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DATN_BE.Tests;

public class DemoDataSeederTests
{
    private sealed class StubCurrentUserService : ICurrentUserService
    {
        public Guid? UserId { get; set; }
        public string? Email { get; set; }
        public string? Username { get; set; }
        public bool IsAuthenticated => UserId.HasValue;
    }

    private static ApplicationDbContext CreateInMemoryContext(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"DemoSeedTest_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options, currentUser);
    }

    [Fact]
    public async Task SeedAsync_populates_comprehensive_demo_data_and_is_idempotent()
    {
        var currentUser = new StubCurrentUserService();
        await using var db = CreateInMemoryContext(currentUser);

        // Chạy lần 1: tạo toàn bộ Core + Demo data
        await DataSeeder.SeedAsync(db, seedDemoData: true);

        var userCount = await db.Users.CountAsync();
        var workspaceCount = await db.Workspaces.CountAsync();
        var projectCount = await db.Projects.CountAsync();
        var boardCount = await db.Boards.CountAsync();
        var sprintCount = await db.Sprints.CountAsync();
        var cardCount = await db.Cards.CountAsync();
        var snapshotCount = await db.SprintCardSnapshots.CountAsync();
        var dependencyCount = await db.CardDependencies.CountAsync();
        var commentCount = await db.CardComments.CountAsync();
        var notificationCount = await db.Notifications.CountAsync();
        var activityCount = await db.ActivityLogs.CountAsync();
        var loginHistoryCount = await db.LoginHistories.CountAsync();
        var preferenceCount = await db.UserBoardPreferences.CountAsync();

        Assert.Equal(16, userCount); // 1 admin + 15 demo users
        Assert.Equal(3, workspaceCount);
        Assert.Equal(5, projectCount);
        Assert.Equal(7, boardCount);
        Assert.Equal(10, sprintCount);
        Assert.True(cardCount >= 80, $"Expected >= 80 cards, got {cardCount}");
        Assert.True(snapshotCount >= 30, $"Expected >= 30 snapshots, got {snapshotCount}");
        Assert.Equal(14, dependencyCount);
        Assert.True(commentCount >= 50, $"Expected >= 50 comments, got {commentCount}");
        Assert.Equal(40, notificationCount);
        Assert.True(activityCount >= 110, $"Expected >= 110 activity logs, got {activityCount}");
        Assert.Equal(30, loginHistoryCount);
        Assert.True(preferenceCount >= 20, $"Expected >= 20 board preferences, got {preferenceCount}");

        // Mỗi CardComment được seed đều phải có đúng 1 ActivityLog Commented chứa commentId & preview
        var commentActivityLogs = await db.ActivityLogs
            .Where(a => a.ActionType == DATN_BE.Modules.Security.Domain.Enum.ActivityActionType.Commented)
            .ToListAsync();
        Assert.Equal(commentCount, commentActivityLogs.Count);
        Assert.All(commentActivityLogs, log =>
        {
            Assert.NotNull(log.DetailsJson);
            Assert.Contains("commentId", log.DetailsJson!);
            Assert.Contains("preview", log.DetailsJson!);
        });

        // Kiểm tra bảo toàn mốc thời gian lịch sử (không bị ghi đè thành UtcNow)
        var now = DateTimeOffset.UtcNow;
        var oldestCard = await db.Cards.OrderBy(c => c.CreatedAt).FirstAsync();
        Assert.True(oldestCard.CreatedAt < now.AddDays(-30), "Historical card CreatedAt should be preserved.");

        // Kiểm tra mọi Sprint Closed đều có SprintCardSnapshot và ClosedAt trong quá khứ
        var closedSprints = await db.Sprints.Where(s => s.Status == SprintStatus.Closed).ToListAsync();
        Assert.Equal(4, closedSprints.Count);
        foreach (var closed in closedSprints)
        {
            var sprintSnapshots = await db.SprintCardSnapshots.Where(s => s.SprintId == closed.Id).ToListAsync();
            Assert.NotEmpty(sprintSnapshots);
            Assert.All(sprintSnapshots, snap => Assert.True(snap.CreatedAt < now.AddDays(-5)));
        }

        // Chạy lần 2: phải idempotent (không nhân đôi dữ liệu)
        await DataSeeder.SeedAsync(db, seedDemoData: true);
        Assert.Equal(userCount, await db.Users.CountAsync());
        Assert.Equal(workspaceCount, await db.Workspaces.CountAsync());
        Assert.Equal(cardCount, await db.Cards.CountAsync());
        Assert.Equal(snapshotCount, await db.SprintCardSnapshots.CountAsync());
    }

    [Fact]
    public async Task Seeded_data_works_with_productivity_and_backlog_queries()
    {
        var currentUser = new StubCurrentUserService();
        await using var db = CreateInMemoryContext(currentUser);
        await DataSeeder.SeedAsync(db, seedDemoData: true);

        var lan = await db.Users.FirstAsync(u => u.Username == "lan.tran");
        currentUser.UserId = lan.Id;

        var tfProject = await db.Projects.FirstAsync(p => p.ProjectKey == "TF");
        var tfSprint1 = await db.Sprints
            .Where(s => s.ProjectId == tfProject.Id && s.Status == SprintStatus.Closed)
            .OrderBy(s => s.StartDate)
            .FirstAsync();
        var auth = new ProjectAuthorizationService(db, currentUser);

        // 1. Test Productivity trên Sprint Closed (đọc từ Snapshot)
        var prodHandler = new GetProjectProductivityQueryHandler(db, currentUser, auth);
        var closedReport = await prodHandler.Handle(
            new GetProjectProductivityQuery(tfProject.Id, sprintId: tfSprint1.Id),
            CancellationToken.None);

        Assert.Equal("Snapshot", closedReport.DataSource);
        Assert.True(closedReport.IsTeamView);
        Assert.NotEmpty(closedReport.Members);
        Assert.Equal(10, closedReport.Summary.TotalAssignedTasks);
        Assert.Equal(8, closedReport.Summary.CompletedTasks);
        Assert.Equal(2, closedReport.Summary.CarryOverTasks);

        // 2. Test Productivity toàn Project (Mixed Kanban + Scrum)
        var projectReport = await prodHandler.Handle(
            new GetProjectProductivityQuery(tfProject.Id),
            CancellationToken.None);

        Assert.Equal("Mixed", projectReport.DataSource);
        Assert.True(projectReport.Summary.TotalAssignedTasks > 0);
        Assert.True(projectReport.Summary.OverdueUnfinishedTasks > 0);

        // 3. Test Backlog & Active/Future Sprints
        var backlogHandler = new GetProjectBacklogQueryHandler(db, auth);
        var backlog = await backlogHandler.Handle(new GetProjectBacklogQuery(tfProject.Id), CancellationToken.None);

        Assert.NotNull(backlog.ActiveSprint);
        Assert.NotEmpty(backlog.FutureSprints);
        Assert.NotEmpty(backlog.ProductBacklogItems);
        Assert.Contains(backlog.ActiveSprint!.Cards, c => c.IsBlocked);
    }
}
