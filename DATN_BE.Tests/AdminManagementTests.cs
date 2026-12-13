using DATN_BE.Modules.Identity.Application.Commands.AdminDeleteWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.AdminRestoreWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.AdminTransferWorkspaceOwner;
using DATN_BE.Modules.Identity.Application.Commands.AdminUpdateWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.RevokeUserSessions;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminBoardInspect;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminLoginHistories;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminOverview;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaceDetail;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaces;
using DATN_BE.Modules.Identity.Domain.Entities;
using DATN_BE.Modules.Workspaces.Domain.Entities;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain.Constants;
using DATN_BE.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DATN_BE.Tests;

public class AdminManagementTests
{
    private sealed class StubCurrentUserService : ICurrentUserService
    {
        public Guid? UserId { get; set; }
        public string? Email { get; set; }
        public string? Username { get; set; }
        public bool IsAuthenticated => UserId.HasValue;
    }

    private static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"AdminTest_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(options, new StubCurrentUserService());
    }

    [Fact]
    public async Task Admin_overview_workspaces_security_and_revoke_sessions_work_on_seeded_data()
    {
        await using var db = CreateInMemoryContext();
        await DataSeeder.SeedAsync(db, seedDemoData: true);

        // 1. Overview
        var overviewHandler = new GetAdminOverviewQueryHandler(db);
        var overview = await overviewHandler.Handle(new GetAdminOverviewQuery(), CancellationToken.None);

        Assert.Equal(16, overview.TotalUsers);
        Assert.Equal(14, overview.ActiveUsers);
        Assert.Equal(2, overview.LockedUsers);
        Assert.Equal(3, overview.TotalWorkspaces);
        Assert.Equal(5, overview.TotalProjects);
        Assert.Equal(7, overview.TotalBoards);
        Assert.True(overview.TotalCards >= 80);
        Assert.Equal(3, overview.ActiveSprints);
        Assert.Equal(5, overview.RecentUsers.Count);
        Assert.NotEmpty(overview.RecentFailedLogins);

        // 2. Workspaces (tìm kiếm + phân trang)
        var wsHandler = new GetAdminWorkspacesQueryHandler(db);
        var allWs = await wsHandler.Handle(new GetAdminWorkspacesQuery(), CancellationToken.None);
        Assert.Equal(3, allWs.TotalCount);

        var filteredWs = await wsHandler.Handle(new GetAdminWorkspacesQuery { Search = "techflow-engineering" }, CancellationToken.None);
        Assert.Single(filteredWs.Items);
        Assert.Equal("minh.nguyen", filteredWs.Items[0].OwnerUsername);
        Assert.Equal(3, filteredWs.Items[0].ProjectsCount);

        // 3. Login Histories (lọc thất bại)
        var loginHandler = new GetAdminLoginHistoriesQueryHandler(db);
        var failedLogins = await loginHandler.Handle(
            new GetAdminLoginHistoriesQuery { IsSuccess = false, PageSize = 20 },
            CancellationToken.None);
        Assert.NotEmpty(failedLogins.Items);
        Assert.All(failedLogins.Items, item => Assert.False(item.IsSuccess));

        // 4. Revoke User Sessions (Force Logout)
        var minh = await db.Users.FirstAsync(u => u.Username == "minh.nguyen");
        db.RefreshTokens.AddRange(
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = minh.Id,
                Token = "active-token-1",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(5)
            },
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = minh.Id,
                Token = "active-token-2",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(3)
            });
        await db.SaveChangesAsync();

        var revokeHandler = new RevokeUserSessionsCommandHandler(db);
        var revokedCount = await revokeHandler.Handle(
            new RevokeUserSessionsCommand { UserId = minh.Id },
            CancellationToken.None);

        Assert.Equal(2, revokedCount);
        var remainingActive = await db.RefreshTokens.CountAsync(
            rt => rt.UserId == minh.Id && rt.RevokedAt == null);
        Assert.Equal(0, remainingActive);
    }

    [Fact]
    public async Task Admin_workspace_detail_board_inspect_update_transfer_owner_delete_and_restore_work()
    {
        await using var db = CreateInMemoryContext();
        await DataSeeder.SeedAsync(db, seedDemoData: true);

        var ws = await db.Workspaces.FirstAsync(w => w.Slug == "techflow-engineering");
        var lan = await db.Users.FirstAsync(u => u.Username == "lan.tran");
        var minh = await db.Users.FirstAsync(u => u.Username == "minh.nguyen");

        // 1. Detail + Board Inspect (Read-Only)
        var detailHandler = new GetAdminWorkspaceDetailQueryHandler(db);
        var detail = await detailHandler.Handle(new GetAdminWorkspaceDetailQuery(ws.Id), CancellationToken.None);
        Assert.Equal(ws.Name, detail.Name);
        Assert.True(detail.OwnerIsActive);
        Assert.NotEmpty(detail.Members);
        Assert.Equal(3, detail.Projects.Count);

        var tfProject = detail.Projects.First(p => p.ProjectKey == "TF");
        Assert.Equal(2, tfProject.Boards.Count);

        var inspectHandler = new GetAdminBoardInspectQueryHandler(db);
        var inspect = await inspectHandler.Handle(new GetAdminBoardInspectQuery(tfProject.Boards[0].Id), CancellationToken.None);
        Assert.Equal(ws.Id, inspect.WorkspaceId);
        Assert.NotEmpty(inspect.Columns);
        Assert.Contains(inspect.Columns, col => col.Cards.Count > 0);

        // 2. Update Workspace (đổi tên + tự cập nhật Slug)
        var updateHandler = new AdminUpdateWorkspaceCommandHandler(db);
        var updated = await updateHandler.Handle(new AdminUpdateWorkspaceCommand
        {
            WorkspaceId = ws.Id,
            Name = "TechFlow Platform",
            Description = "Mô tả đã chuẩn hóa bởi Admin"
        }, CancellationToken.None);
        Assert.Equal("TechFlow Platform", updated.Name);
        Assert.Equal("techflow-platform", updated.Slug);
        Assert.Equal("Mô tả đã chuẩn hóa bởi Admin", updated.Description);

        // 3. Transfer Ownership (minh -> lan)
        var transferHandler = new AdminTransferWorkspaceOwnerCommandHandler(db);
        var transferred = await transferHandler.Handle(new AdminTransferWorkspaceOwnerCommand
        {
            WorkspaceId = ws.Id,
            NewOwnerId = lan.Id
        }, CancellationToken.None);
        Assert.True(transferred);

        var wsAfterTransfer = await db.Workspaces.Include(w => w.Members).ThenInclude(m => m.Role)
            .FirstAsync(w => w.Id == ws.Id);
        Assert.Equal(lan.Id, wsAfterTransfer.OwnerId);
        Assert.Equal(RoleConstants.WorkspaceOwner, wsAfterTransfer.Members.First(m => m.UserId == lan.Id).Role.Name);
        Assert.Equal(RoleConstants.WorkspaceMember, wsAfterTransfer.Members.First(m => m.UserId == minh.Id).Role.Name);

        // 4. Soft Delete + kiểm tra không hồi sinh nhầm thẻ đã xóa từ trước + xử lý trùng Slug khi Restore
        var preDeletedCard = await db.Cards.FirstAsync(c => c.Column.Board.Project.WorkspaceId == ws.Id);
        preDeletedCard.IsDeleted = true;
        preDeletedCard.DeletedAt = DateTimeOffset.UtcNow.AddDays(-5);
        await db.SaveChangesAsync();

        var activeCardsBeforeDelete = await db.Cards.CountAsync(c => c.Column.Board.Project.WorkspaceId == ws.Id);

        var deleteHandler = new AdminDeleteWorkspaceCommandHandler(db);
        await deleteHandler.Handle(new AdminDeleteWorkspaceCommand { WorkspaceId = ws.Id }, CancellationToken.None);

        var deletedList = await new GetAdminWorkspacesQueryHandler(db)
            .Handle(new GetAdminWorkspacesQuery { IsDeleted = true }, CancellationToken.None);
        Assert.Single(deletedList.Items);
        Assert.Equal(ws.Id, deletedList.Items[0].Id);
        Assert.Equal(3, deletedList.Items[0].ProjectsCount);

        // Tạo 1 workspace active mới chiếm đúng slug "techflow-platform" để test chống trùng slug khi Restore
        db.Workspaces.Add(new Workspace
        {
            Id = Guid.NewGuid(),
            Name = "TechFlow Platform",
            Slug = "techflow-platform",
            OwnerId = minh.Id
        });
        await db.SaveChangesAsync();

        var restoreHandler = new AdminRestoreWorkspaceCommandHandler(db);
        var restored = await restoreHandler.Handle(new AdminRestoreWorkspaceCommand { WorkspaceId = ws.Id }, CancellationToken.None);
        Assert.False(restored.IsDeleted);
        Assert.NotEqual("techflow-platform", restored.Slug);
        Assert.StartsWith("techflow-platform-", restored.Slug);

        // Số thẻ active sau restore phải khớp đúng trước lúc xóa, và thẻ preDeletedCard vẫn phải đang bị xóa!
        var activeCardsAfterRestore = await db.Cards.CountAsync(c => c.Column.Board.Project.WorkspaceId == ws.Id);
        Assert.Equal(activeCardsBeforeDelete, activeCardsAfterRestore);
        var preDeletedStillDeleted = await db.Cards.IgnoreQueryFilters()
            .Where(c => c.Id == preDeletedCard.Id)
            .Select(c => c.IsDeleted)
            .FirstAsync();
        Assert.True(preDeletedStillDeleted);
    }
}
