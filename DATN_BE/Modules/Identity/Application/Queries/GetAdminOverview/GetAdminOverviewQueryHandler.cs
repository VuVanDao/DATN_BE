using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Shared.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminOverview
{
    public class GetAdminOverviewQueryHandler : IRequestHandler<GetAdminOverviewQuery, AdminOverviewDto>
    {
        private readonly IApplicationDbContext _context;

        public GetAdminOverviewQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminOverviewDto> Handle(GetAdminOverviewQuery request, CancellationToken cancellationToken)
        {
            var now = DateTimeOffset.UtcNow;
            var sevenDaysAgo = now.AddDays(-7);

            var totalUsers = await _context.Users.CountAsync(cancellationToken);
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive, cancellationToken);
            var lockedUsers = totalUsers - activeUsers;

            var totalWorkspaces = await _context.Workspaces.CountAsync(cancellationToken);
            var totalProjects = await _context.Projects.CountAsync(cancellationToken);
            var totalBoards = await _context.Boards.CountAsync(cancellationToken);
            var totalCards = await _context.Cards.CountAsync(cancellationToken);
            var completedCards = await _context.Cards.CountAsync(
                c => c.IsCompleted || c.Column.IsDoneColumn, cancellationToken);
            var activeSprints = await _context.Sprints.CountAsync(
                s => s.Status == SprintStatus.Active, cancellationToken);

            var totalLoginsLast7Days = await _context.LoginHistories.CountAsync(
                l => l.CreatedAt >= sevenDaysAgo, cancellationToken);
            var failedLoginsLast7Days = await _context.LoginHistories.CountAsync(
                l => l.CreatedAt >= sevenDaysAgo && !l.IsSuccess, cancellationToken);
            var activeSessionsCount = await _context.RefreshTokens.CountAsync(
                rt => rt.RevokedAt == null && rt.ExpiresAt > now, cancellationToken);

            var recentUsers = await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .Select(u => new UserManagementDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    Username = u.Username,
                    AvatarUrl = u.AvatarUrl,
                    Bio = u.Bio,
                    IsActive = u.IsActive,
                    IsDeleted = u.IsDeleted,
                    CreatedAt = u.CreatedAt,
                    Role = u.Role.Name
                })
                .ToListAsync(cancellationToken);

            var recentFailedLogins = await _context.LoginHistories
                .AsNoTracking()
                .Where(l => !l.IsSuccess)
                .OrderByDescending(l => l.CreatedAt)
                .Take(5)
                .Select(l => new AdminLoginHistoryDto
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    Username = l.User != null ? l.User.Username : null,
                    EmailAttempted = l.EmailAttempted,
                    IpAddress = l.IpAddress,
                    UserAgent = l.UserAgent,
                    IsSuccess = l.IsSuccess,
                    FailureReason = l.FailureReason,
                    CreatedAt = l.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new AdminOverviewDto
            {
                TotalUsers = totalUsers,
                ActiveUsers = activeUsers,
                LockedUsers = lockedUsers,
                TotalWorkspaces = totalWorkspaces,
                TotalProjects = totalProjects,
                TotalBoards = totalBoards,
                TotalCards = totalCards,
                CompletedCards = completedCards,
                ActiveSprints = activeSprints,
                TotalLoginsLast7Days = totalLoginsLast7Days,
                FailedLoginsLast7Days = failedLoginsLast7Days,
                ActiveSessionsCount = activeSessionsCount,
                RecentUsers = recentUsers,
                RecentFailedLogins = recentFailedLogins
            };
        }
    }
}
