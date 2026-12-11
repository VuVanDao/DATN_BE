using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DATN_BE.Modules.ProjectManagement.Application.DTOs;
using DATN_BE.Modules.ProjectManagement.Application.Services;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.ProjectManagement.Application.Queries.GetProjectProductivity
{
    public class GetProjectProductivityQueryHandler : IRequestHandler<GetProjectProductivityQuery, ProjectProductivityReportDto>
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;
        private readonly IProjectAuthorizationService _authorizationService;
        public GetProjectProductivityQueryHandler(IApplicationDbContext context, ICurrentUserService currentUserService, IProjectAuthorizationService authorizationService)
        {
            _context = context;
            _currentUserService = currentUserService;
            _authorizationService = authorizationService;
        }
        public async Task<ProjectProductivityReportDto> Handle(GetProjectProductivityQuery request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUserService.UserId
                ?? throw new UnauthorizedException("Bạn cần đăng nhập để xem báo cáo năng suất.");

            await _authorizationService.EnsureCanViewProjectAsync((Guid)request.ProjectId!, cancellationToken);
            var project = await _context.Projects
               .AsNoTracking()
               .Where(p => p.Id == request.ProjectId)
               .Select(p => new
               {
                   p.Id,
                   p.Name,
                   WorkspaceOwnerId = p.Workspace.OwnerId
               })
               .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException("Dự án không tồn tại.");

            var allProjectMembers = await _context.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.ProjectId == project.Id)
                .Select(pm => new ProjectMemberDto
                {
                    UserId = pm.UserId,
                    Username = pm.User.Username,
                    Email = pm.User.Email,
                    AvatarUrl = pm.User.AvatarUrl,
                    RoleId = pm.RoleId,
                    RoleName = pm.Role.Name,
                    JobTitle = pm.JobTitle,
                    JoinedAt = pm.JoinedAt
                })
                .ToListAsync(cancellationToken);
                
            var isProjectLeader = allProjectMembers.Any(pm => pm.RoleName == RoleConstants.ProjectLeader && pm.UserId == currentUserId);

            var isTeamView = project.WorkspaceOwnerId == currentUserId || isProjectLeader;

            var targetMembers = isTeamView ? allProjectMembers : allProjectMembers.Where(m => m.UserId == currentUserId).ToList();

            var now = DateTimeOffset.UtcNow;
            var evaluationTime = now;
            var dataSource = "Live";

            Guid? resolvedBoardId = request.BoardId;
            string? resolvedBoardTitle = null;
            BoardType? resolvedBoardType = null;
            Guid? resolvedSprintId = null;
            string? resolvedSprintName = null;
            DateTimeOffset? resolvedFromDate = null;
            DateTimeOffset? resolvedToDate = null;

            List<ProductivityTaskItem> tasks;

            if (request.SprintId.HasValue)
            {
                // CASE A: Lọc theo 1 Sprint cụ thể (Scrum)
                var sprint = await _context.Sprints
                    .AsNoTracking()
                    .Where(s => s.Id == request.SprintId.Value && s.ProjectId == project.Id)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Status,
                        s.StartDate,
                        s.EndDate,
                        s.BoardId,
                        BoardTitle = s.Board.Title,
                        BoardType = s.Board.Type
                    })
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new NotFoundException("Sprint không tồn tại trong dự án này.");

                if (request.BoardId.HasValue && sprint.BoardId != request.BoardId.Value)
                {
                    throw new BadRequestException("Sprint được chọn không thuộc bảng (Board) này.");
                }

                resolvedBoardId = sprint.BoardId;
                resolvedBoardTitle = sprint.BoardTitle;
                resolvedBoardType = sprint.BoardType;
                resolvedSprintId = sprint.Id;
                resolvedSprintName = sprint.Name;
                resolvedFromDate = sprint.StartDate;
                resolvedToDate = sprint.EndDate;

                (tasks, dataSource, evaluationTime) = await LoadSingleSprintTasksAsync(
                   sprint.Id, sprint.Status, sprint.EndDate, now, cancellationToken);
            }
            else
            {
                var toDate = request.ToDate ?? now;
                var fromDate = request.FromDate ?? toDate.AddDays(-30);
                resolvedFromDate = fromDate;
                resolvedToDate = toDate;
                evaluationTime = toDate < now ? toDate : now;

                // CASE B: Lọc theo 1 Board cụ thể (Kanban hoặc tổng hợp Scrum theo ngày)
                if (request.BoardId.HasValue)
                {
                    var board = await _context.Boards
                       .AsNoTracking()
                       .Where(b => b.Id == request.BoardId.Value && b.ProjectId == project.Id)
                       .Select(b => new { b.Id, b.Title, b.Type })
                       .FirstOrDefaultAsync(cancellationToken)
                       ?? throw new NotFoundException("Bảng (Board) không tồn tại trong dự án này.");

                    resolvedBoardId = board.Id;
                    resolvedBoardTitle = board.Title;
                    resolvedBoardType = board.Type;

                    if (board.Type == BoardType.Kanban)
                    {
                        tasks = await LoadKanbanTasksAsync(project.Id, board.Id, fromDate, toDate, cancellationToken);
                        dataSource = "Live";
                    }
                    else
                    {
                        (tasks, dataSource) = await LoadScrumRangeTasksAsync(
                            project.Id, board.Id, fromDate, toDate, cancellationToken);
                    }
                }
                else
                {
                    // CASE C: Tổng hợp toàn Project (gộp tất cả Board Kanban + Board Scrum)
                    var kanbanTasks = await LoadKanbanTasksAsync(project.Id, null, fromDate, toDate, cancellationToken);
                    var (scrumTasks, scrumSource) = await LoadScrumRangeTasksAsync(
                        project.Id, null, fromDate, toDate, cancellationToken);

                    tasks = new List<ProductivityTaskItem>(kanbanTasks.Count + scrumTasks.Count);
                    tasks.AddRange(kanbanTasks);
                    tasks.AddRange(scrumTasks);

                    dataSource = (kanbanTasks.Count > 0 && scrumSource != "Live") ? "Mixed" : scrumSource;
                }
            }
            var tasksByAssignee = tasks
                .GroupBy(t => t.AssigneeId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<ProductivityTaskItem>)g.ToList());

            var memberReports = targetMembers
                .Select(member =>
                    {
                        var memberTasks = tasksByAssignee.TryGetValue(member.UserId, out var list)
                            ? list
                            : Array.Empty<ProductivityTaskItem>();

                        return ProductivityCalculator.CalculateMember(member, memberTasks, evaluationTime);
                    })
                .OrderByDescending(m => m.ProductivityScore.HasValue)
                .ThenByDescending(m => m.ProductivityScore)
                .ThenByDescending(m => m.CompletedTasks)
                .ThenBy(m => m.Username)
                .ToList();
            return new ProjectProductivityReportDto
            {
                ProjectId = project.Id,
                ProjectName = project.Name,
                BoardId = resolvedBoardId,
                BoardTitle = resolvedBoardTitle,
                BoardType = resolvedBoardType,
                SprintId = resolvedSprintId,
                SprintName = resolvedSprintName,
                FromDate = resolvedFromDate,
                ToDate = resolvedToDate,
                DataSource = dataSource,
                IsTeamView = isTeamView,
                Summary = ProductivityCalculator.CalculateSummary(memberReports),
                Members = memberReports
            };
        }
        // Đọc dữ liệu cho 1 Sprint cụ thể 
        private async Task<(List<ProductivityTaskItem> Tasks, string DataSource, DateTimeOffset EvalTime)> LoadSingleSprintTasksAsync(Guid sprintId,
               SprintStatus status,
               DateTimeOffset sprintEndDate,
               DateTimeOffset now,
               CancellationToken cancellationToken)
        {
            if (status == SprintStatus.Closed)
            {
                var snapshots = await _context.SprintCardSnapshots
                    .AsNoTracking()
                    .Where(s => s.SprintId == sprintId && s.AssigneeId.HasValue)
                    .Select(s => new
                    {
                        AssigneeId = s.AssigneeId!.Value,
                        s.WasCompleted,
                        s.WasOnTime,
                        s.IsCarriedOver,
                        s.DueDate,
                        s.CompletedAt,
                        s.StoryPoints,
                        s.Priority,
                        s.CreatedAt,
                    })
                    .ToListAsync(cancellationToken);
                if (snapshots.Count > 0)
                {
                    var closedAt = snapshots.Max(s => s.CreatedAt);
                    var items = snapshots.Select(s => new ProductivityTaskItem
                    {
                        AssigneeId = s.AssigneeId,
                        IsCompleted = s.WasCompleted,
                        EffectiveDeadline = s.DueDate ?? sprintEndDate,
                        CompletedAt = s.CompletedAt,
                        Weight = ProductivityCalculator.ResolveWeight(s.StoryPoints, s.Priority),
                        StoryPoints = s.StoryPoints ?? 0,
                        IsCarriedOver = s.IsCarriedOver,
                        LockedOnTimeResult = s.WasOnTime
                    }).ToList();
                    return (items, "Snapshot", closedAt);
                }
            }

            // Sprint đang Active/Future 
            var liveCards = await _context.Cards
               .AsNoTracking()
               .Where(c => c.SprintId == sprintId && c.AssigneeId.HasValue)
               .Select(c => new
               {
                   AssigneeId = c.AssigneeId!.Value,
                   IsCompleted = c.IsCompleted || c.Column.IsDoneColumn,
                   c.DueDate,
                   c.CompletedAt,
                   c.StoryPoints,
                   c.Priority,
               })
               .ToListAsync(cancellationToken);
            var liveItems = liveCards.Select(c => new ProductivityTaskItem
            {
                AssigneeId = c.AssigneeId,
                IsCompleted = c.IsCompleted,
                EffectiveDeadline = c.DueDate ?? sprintEndDate,
                CompletedAt = c.CompletedAt,
                Weight = ProductivityCalculator.ResolveWeight(c.StoryPoints, c.Priority),
                StoryPoints = c.StoryPoints ?? 0,
                IsCarriedOver = false,
                LockedOnTimeResult = null
            }).ToList();
            var evalTime = status == SprintStatus.Active ? now : sprintEndDate;
            return (liveItems, "Live", evalTime);
        }
        // Đọc dữ liệu live từ các Board Kanban theo khoảng ngày
        private async Task<List<ProductivityTaskItem>> LoadKanbanTasksAsync(
            Guid projectId,
            Guid? boardId,
            DateTimeOffset fromDate,
            DateTimeOffset toDate,
            CancellationToken ct)
        {
            var query = _context.Cards
              .AsNoTracking()
              .Where(c => c.Column.Board.ProjectId == projectId
                       && c.Column.Board.Type == BoardType.Kanban
                       && c.AssigneeId.HasValue);
            if (boardId.HasValue)
            {
                query = query.Where(c => c.Column.BoardId == boardId.Value);
            }
            // điều kiện lọc Kanban trong khoảng [fromDate, toDate]
            query = query.Where(c =>
                // 1. Hoàn thành trong kỳ
                ((c.IsCompleted || c.Column.IsDoneColumn) &&
                (c.CompletedAt ?? c.UpdatedAt) >= fromDate &&
                (c.CompletedAt ?? c.UpdatedAt) <= toDate)
                ||
                // Có hạn chót rơi vào kỳ
                (c.DueDate.HasValue && c.DueDate.Value >= fromDate && c.DueDate.Value <= toDate)
                ||
                // Vẫn đang mở (chưa xong) và đã tồn tại từ trước/trong kỳ
                (!(c.IsCompleted || c.Column.IsDoneColumn) && c.CreatedAt <= toDate)
            );

            var cards = await query
                .Select(c => new
                {
                    AssigneeId = c.AssigneeId!.Value,
                    IsCompleted = c.IsCompleted || c.Column.IsDoneColumn,
                    c.DueDate,
                    c.CompletedAt,
                    c.StoryPoints,
                    c.Priority
                })
                .ToListAsync(ct);

            return cards.Select(c => new ProductivityTaskItem
            {
                AssigneeId = c.AssigneeId,
                IsCompleted = c.IsCompleted,
                EffectiveDeadline = c.DueDate,
                CompletedAt = c.CompletedAt,
                Weight = ProductivityCalculator.ResolveWeight(c.StoryPoints, c.Priority),
                StoryPoints = c.StoryPoints ?? 0,
                IsCarriedOver = false,
                LockedOnTimeResult = null
            }).ToList();
        }
        
        // Tổng hợp các Sprint Scrum giao với khoảng [fromDate, toDate] 
         private async Task<(List<ProductivityTaskItem> Tasks, string DataSource)> LoadScrumRangeTasksAsync(
            Guid projectId,
            Guid? boardId,
            DateTimeOffset fromDate,
            DateTimeOffset toDate,
            CancellationToken ct)
        {
            var sprintQuery = _context.Sprints
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId
                         && s.Board.Type == BoardType.Scrum
                         && s.Status != SprintStatus.Future
                         && s.StartDate <= toDate
                         && s.EndDate >= fromDate);
            if (boardId.HasValue)
            {
                sprintQuery = sprintQuery.Where(s => s.BoardId == boardId.Value);
            }
            var sprints = await sprintQuery
               .Select(s => new { s.Id, s.Status, s.EndDate, s.StartDate })
               .ToListAsync(ct);

            if (sprints.Count == 0)
            {
                return (new List<ProductivityTaskItem>(), "Live");
            }

            var closedSprintIds = sprints.Where(s => s.Status == SprintStatus.Closed).Select(s => s.Id).ToList();
            var activeSprintIds = sprints.Where(s => s.Status == SprintStatus.Active).Select(s => s.Id).ToList();
            var sprintEndMap = sprints.ToDictionary(s => s.Id, s => s.EndDate);

            var result = new List<ProductivityTaskItem>();
            bool hasSnapshots = false;
            bool hasLive = false;

            // A. Sprint đã đóng -> đọc từ SprintCardSnapshots
            if (closedSprintIds.Count > 0)
            {
                var snapshots = await _context.SprintCardSnapshots
                    .AsNoTracking()
                    .Where(s => closedSprintIds.Contains(s.SprintId) && s.AssigneeId.HasValue)
                    .Select(s => new
                    {
                        s.SprintId,
                        AssigneeId = s.AssigneeId!.Value,
                        s.WasCompleted,
                        s.WasOnTime,
                        s.IsCarriedOver,
                        s.DueDate,
                        s.CompletedAt,
                        s.StoryPoints,
                        s.Priority
                    })
                    .ToListAsync(ct);
                if (snapshots.Count > 0)
                {
                    hasSnapshots = true;
                    result.AddRange(snapshots.Select(s => new ProductivityTaskItem
                    {
                        AssigneeId = s.AssigneeId,
                        IsCompleted = s.WasCompleted,
                        EffectiveDeadline = s.DueDate ?? sprintEndMap[s.SprintId],
                        CompletedAt = s.CompletedAt,
                        Weight = ProductivityCalculator.ResolveWeight(s.StoryPoints, s.Priority),
                        StoryPoints = s.StoryPoints ?? 0,
                        IsCarriedOver = s.IsCarriedOver,
                        LockedOnTimeResult = s.WasOnTime
                    }));
                }
            }
            // B. Sprint đang chạy -> đọc live từ Cards
            if (activeSprintIds.Count > 0)
            {
                var liveCards = await _context.Cards
                    .AsNoTracking()
                    .Where(c => c.SprintId.HasValue
                             && activeSprintIds.Contains(c.SprintId.Value)
                             && c.AssigneeId.HasValue)
                    .Select(c => new
                    {
                        SprintId = c.SprintId!.Value,
                        AssigneeId = c.AssigneeId!.Value,
                        IsCompleted = c.IsCompleted || c.Column.IsDoneColumn,
                        c.DueDate,
                        c.CompletedAt,
                        c.StoryPoints,
                        c.Priority
                    })
                    .ToListAsync(ct);
                if (liveCards.Count > 0)
                {
                    hasLive = true;
                    result.AddRange(liveCards.Select(c => new ProductivityTaskItem
                    {
                        AssigneeId = c.AssigneeId,
                        IsCompleted = c.IsCompleted,
                        EffectiveDeadline = c.DueDate ?? sprintEndMap[c.SprintId],
                        CompletedAt = c.CompletedAt,
                        Weight = ProductivityCalculator.ResolveWeight(c.StoryPoints, c.Priority),
                        StoryPoints = c.StoryPoints ?? 0,
                        IsCarriedOver = false,
                        LockedOnTimeResult = null
                    }));
                }
            }
            var source = (hasSnapshots, hasLive) switch
            {
                (true, true) => "Mixed",
                (true, false) => "Snapshot",
                _ => "Live"
            };
            return (result, source);
        }
    }
}