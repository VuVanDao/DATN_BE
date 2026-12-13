using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Utils;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminUpdateWorkspace
{
    public class AdminUpdateWorkspaceCommandHandler : IRequestHandler<AdminUpdateWorkspaceCommand, AdminWorkspaceDto>
    {
        private readonly IApplicationDbContext _context;

        public AdminUpdateWorkspaceCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminWorkspaceDto> Handle(AdminUpdateWorkspaceCommand request, CancellationToken cancellationToken)
        {
            var workspace = await _context.Workspaces
                .FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy không gian làm việc đang hoạt động.");

            var normalizedName = request.Name.Trim();
            if (!string.Equals(workspace.Name, normalizedName, StringComparison.OrdinalIgnoreCase))
            {
                var baseSlug = SlugHelper.GenerateSlug(normalizedName);
                if (string.IsNullOrWhiteSpace(baseSlug))
                {
                    baseSlug = "workspace";
                }
                if (baseSlug.Length > 100)
                {
                    baseSlug = baseSlug[..100].TrimEnd('-');
                }

                var existingSlugs = await _context.Workspaces
                    .Where(w => (w.Slug == baseSlug || w.Slug.StartsWith(baseSlug + "-")) && w.Id != workspace.Id)
                    .Select(w => w.Slug)
                    .ToHashSetAsync(cancellationToken);

                var newSlug = baseSlug;
                while (existingSlugs.Contains(newSlug))
                {
                    newSlug = $"{baseSlug}-{SlugHelper.GenerateShortCode(6)}";
                }

                workspace.Name = normalizedName;
                workspace.Slug = newSlug;
            }
            else
            {
                workspace.Name = normalizedName;
            }

            workspace.Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

            await _context.SaveChangesAsync(cancellationToken);

            return await _context.Workspaces
                .AsNoTracking()
                .Where(w => w.Id == workspace.Id)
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
                    ProjectsCount = w.Projects.Count,
                    IsDeleted = w.IsDeleted,
                    DeletedAt = w.DeletedAt,
                    CreatedAt = w.CreatedAt
                })
                .FirstAsync(cancellationToken);
        }
    }
}
