using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaceDetail
{
    public class GetAdminWorkspaceDetailQueryHandler : IRequestHandler<GetAdminWorkspaceDetailQuery, AdminWorkspaceDetailDto>
    {
        private readonly IApplicationDbContext _context;

        public GetAdminWorkspaceDetailQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminWorkspaceDetailDto> Handle(GetAdminWorkspaceDetailQuery request, CancellationToken cancellationToken)
        {
            var workspace = await _context.Workspaces
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(w => w.Id == request.WorkspaceId)
                .Select(w => new
                {
                    w.Id,
                    w.Name,
                    w.Slug,
                    w.Description,
                    w.OwnerId,
                    OwnerUsername = w.Owner != null ? w.Owner.Username : string.Empty,
                    OwnerEmail = w.Owner != null ? w.Owner.Email : string.Empty,
                    OwnerIsActive = w.Owner != null && w.Owner.IsActive && !w.Owner.IsDeleted,
                    w.IsDeleted,
                    w.DeletedAt,
                    w.CreatedAt,
                    w.UpdatedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Không gian làm việc không tồn tại.");

            var members = await _context.WorkspaceMembers
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(wm => wm.WorkspaceId == workspace.Id)
                .OrderBy(wm => wm.JoinAt)
                .Select(wm => new AdminWorkspaceMemberDto
                {
                    UserId = wm.UserId,
                    Username = wm.User != null ? wm.User.Username : string.Empty,
                    Email = wm.User != null ? wm.User.Email : string.Empty,
                    RoleName = wm.Role != null ? wm.Role.Name : string.Empty,
                    IsActive = wm.User != null && wm.User.IsActive,
                    IsDeleted = wm.User != null && wm.User.IsDeleted,
                    JoinAt = wm.JoinAt
                })
                .ToListAsync(cancellationToken);

            var wsDeletedAt = workspace.DeletedAt;
            var projectsQuery = workspace.IsDeleted
                ? _context.Projects.IgnoreQueryFilters().AsNoTracking()
                    .Where(p => p.WorkspaceId == workspace.Id && p.IsDeleted && p.DeletedAt == wsDeletedAt)
                : _context.Projects.AsNoTracking()
                    .Where(p => p.WorkspaceId == workspace.Id);

            var projects = await projectsQuery
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new AdminProjectSummaryDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    ProjectKey = p.ProjectKey,
                    Description = p.Description,
                    MembersCount = p.ProjectMembers.Count,
                    SprintsCount = workspace.IsDeleted
                        ? p.Sprints.Count(s => s.IsDeleted && s.DeletedAt == wsDeletedAt)
                        : p.Sprints.Count,
                    CreatedAt = p.CreatedAt,
                    Boards = p.Boards
                        .Where(b => workspace.IsDeleted ? (b.IsDeleted && b.DeletedAt == wsDeletedAt) : !b.IsDeleted)
                        .OrderBy(b => b.CreatedAt)
                        .Select(b => new AdminBoardSummaryDto
                        {
                            Id = b.Id,
                            Title = b.Title,
                            Slug = b.Slug,
                            Type = b.Type.ToString(),
                            ColumnsCount = b.Columns.Count(col => workspace.IsDeleted ? (col.IsDeleted && col.DeletedAt == wsDeletedAt) : !col.IsDeleted),
                            TotalCards = b.Columns
                                .Where(col => workspace.IsDeleted ? (col.IsDeleted && col.DeletedAt == wsDeletedAt) : !col.IsDeleted)
                                .SelectMany(col => col.Cards)
                                .Count(c => workspace.IsDeleted ? (c.IsDeleted && c.DeletedAt == wsDeletedAt) : !c.IsDeleted),
                            CompletedCards = b.Columns
                                .Where(col => workspace.IsDeleted ? (col.IsDeleted && col.DeletedAt == wsDeletedAt) : !col.IsDeleted)
                                .SelectMany(col => col.Cards)
                                .Count(c => (workspace.IsDeleted ? (c.IsDeleted && c.DeletedAt == wsDeletedAt) : !c.IsDeleted)
                                            && (c.IsCompleted || c.Column.IsDoneColumn)),
                            SprintsCount = b.Sprints.Count(s => workspace.IsDeleted ? (s.IsDeleted && s.DeletedAt == wsDeletedAt) : !s.IsDeleted),
                            CreatedAt = b.CreatedAt
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            return new AdminWorkspaceDetailDto
            {
                Id = workspace.Id,
                Name = workspace.Name,
                Slug = workspace.Slug,
                Description = workspace.Description,
                OwnerId = workspace.OwnerId,
                OwnerUsername = workspace.OwnerUsername,
                OwnerEmail = workspace.OwnerEmail,
                OwnerIsActive = workspace.OwnerIsActive,
                IsDeleted = workspace.IsDeleted,
                DeletedAt = workspace.DeletedAt,
                CreatedAt = workspace.CreatedAt,
                UpdatedAt = workspace.UpdatedAt,
                Members = members,
                Projects = projects
            };
        }
    }
}
