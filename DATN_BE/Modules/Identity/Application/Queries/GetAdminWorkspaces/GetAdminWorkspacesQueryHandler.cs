using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Application.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaces
{
    public class GetAdminWorkspacesQueryHandler : IRequestHandler<GetAdminWorkspacesQuery, PagedResult<AdminWorkspaceDto>>
    {
        private readonly IApplicationDbContext _context;

        public GetAdminWorkspacesQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminWorkspaceDto>> Handle(GetAdminWorkspacesQuery request, CancellationToken cancellationToken)
        {
            var query = request.IsDeleted
                ? _context.Workspaces.IgnoreQueryFilters().AsNoTracking().Where(w => w.IsDeleted)
                : _context.Workspaces.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim().ToLower();
                query = query.Where(w =>
                    w.Name.ToLower().Contains(search) ||
                    w.Slug.ToLower().Contains(search) ||
                    (w.Owner != null && w.Owner.Username.ToLower().Contains(search)) ||
                    (w.Owner != null && w.Owner.Email.ToLower().Contains(search)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var pageIndex = request.PageIndex < 1 ? 1 : request.PageIndex;
            var pageSize = request.PageSize < 1 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

            var orderedQuery = request.IsDeleted
                ? query.OrderByDescending(w => w.DeletedAt).ThenByDescending(w => w.CreatedAt)
                : query.OrderByDescending(w => w.CreatedAt);

            var items = await orderedQuery
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(w => new AdminWorkspaceDto
                {
                    Id = w.Id,
                    Name = w.Name,
                    Slug = w.Slug,
                    Description = w.Description,
                    OwnerId = w.OwnerId,
                    OwnerUsername = w.Owner != null ? w.Owner.Username : string.Empty,
                    OwnerEmail = w.Owner != null ? w.Owner.Email : string.Empty,
                    OwnerIsActive = w.Owner != null && w.Owner.IsActive && !w.Owner.IsDeleted,
                    MembersCount = w.Members.Count,
                    ProjectsCount = request.IsDeleted
                        ? w.Projects.Count(p => p.IsDeleted && p.DeletedAt == w.DeletedAt)
                        : w.Projects.Count,
                    IsDeleted = w.IsDeleted,
                    DeletedAt = w.DeletedAt,
                    CreatedAt = w.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<AdminWorkspaceDto>(items, totalCount, pageIndex, pageSize);
        }
    }
}
