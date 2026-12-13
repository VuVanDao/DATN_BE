using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain;
using DATN_BE.Shared.Utils;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminRestoreWorkspace
{
    public class AdminRestoreWorkspaceCommandHandler : IRequestHandler<AdminRestoreWorkspaceCommand, AdminWorkspaceDto>
    {
        private readonly IApplicationDbContext _context;

        public AdminRestoreWorkspaceCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminWorkspaceDto> Handle(AdminRestoreWorkspaceCommand request, CancellationToken cancellationToken)
        {
            var workspace = await _context.Workspaces
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy không gian làm việc.");

            if (!workspace.IsDeleted)
            {
                throw new BadRequestException("Không gian làm việc này hiện đang hoạt động, không cần khôi phục.");
            }

            var slugTaken = await _context.Workspaces
                .AnyAsync(w => w.Slug == workspace.Slug && w.Id != workspace.Id, cancellationToken);

            if (slugTaken)
            {
                var baseSlug = workspace.Slug.Length > 100
                    ? workspace.Slug[..100].TrimEnd('-')
                    : workspace.Slug;

                var existingSlugs = await _context.Workspaces
                    .Where(w => w.Slug.StartsWith(baseSlug + "-"))
                    .Select(w => w.Slug)
                    .ToHashSetAsync(cancellationToken);

                string candidate;
                do
                {
                    candidate = $"{baseSlug}-{SlugHelper.GenerateShortCode(6)}";
                } while (existingSlugs.Contains(candidate));

                workspace.Slug = candidate;
            }

            var deletedAt = workspace.DeletedAt;

            if (deletedAt.HasValue)
            {
                var projects = await _context.Projects
                    .IgnoreQueryFilters()
                    .Where(p => p.WorkspaceId == workspace.Id && p.IsDeleted && p.DeletedAt == deletedAt)
                    .ToListAsync(cancellationToken);

                var boards = await _context.Boards
                    .IgnoreQueryFilters()
                    .Where(b => b.Project.WorkspaceId == workspace.Id && b.IsDeleted && b.DeletedAt == deletedAt)
                    .ToListAsync(cancellationToken);

                var sprints = await _context.Sprints
                    .IgnoreQueryFilters()
                    .Where(s => s.Project.WorkspaceId == workspace.Id && s.IsDeleted && s.DeletedAt == deletedAt)
                    .ToListAsync(cancellationToken);

                var columns = await _context.Columns
                    .IgnoreQueryFilters()
                    .Where(col => col.Board.Project.WorkspaceId == workspace.Id && col.IsDeleted && col.DeletedAt == deletedAt)
                    .ToListAsync(cancellationToken);

                var cards = await _context.Cards
                    .IgnoreQueryFilters()
                    .Where(c => c.Column.Board.Project.WorkspaceId == workspace.Id && c.IsDeleted && c.DeletedAt == deletedAt)
                    .ToListAsync(cancellationToken);

                var cardIds = cards.Select(c => c.Id).ToList();
                var comments = cardIds.Count > 0
                    ? await _context.CardComments
                        .IgnoreQueryFilters()
                        .Where(cc => cardIds.Contains(cc.CardId) && cc.IsDeleted && cc.DeletedAt == deletedAt)
                        .ToListAsync(cancellationToken)
                    : new List<CardComment>();

                foreach (var entity in projects.Cast<ISoftDelete>()
                    .Concat(boards)
                    .Concat(sprints)
                    .Concat(columns)
                    .Concat(cards)
                    .Concat(comments))
                {
                    entity.IsDeleted = false;
                    entity.DeletedAt = null;
                }
            }

            workspace.IsDeleted = false;
            workspace.DeletedAt = null;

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
