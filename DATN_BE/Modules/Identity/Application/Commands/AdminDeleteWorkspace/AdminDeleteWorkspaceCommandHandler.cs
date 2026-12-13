using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminDeleteWorkspace
{
    public class AdminDeleteWorkspaceCommandHandler : IRequestHandler<AdminDeleteWorkspaceCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public AdminDeleteWorkspaceCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(AdminDeleteWorkspaceCommand request, CancellationToken cancellationToken)
        {
            var workspace = await _context.Workspaces
                .FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy không gian làm việc hoặc đã bị xóa.");

            var now = DateTimeOffset.UtcNow;

            var projects = await _context.Projects
                .IgnoreQueryFilters()
                .Where(p => p.WorkspaceId == workspace.Id && !p.IsDeleted)
                .ToListAsync(cancellationToken);

            var boards = await _context.Boards
                .IgnoreQueryFilters()
                .Where(b => b.Project.WorkspaceId == workspace.Id && !b.IsDeleted)
                .ToListAsync(cancellationToken);

            var sprints = await _context.Sprints
                .IgnoreQueryFilters()
                .Where(s => s.Project.WorkspaceId == workspace.Id && !s.IsDeleted)
                .ToListAsync(cancellationToken);

            var columns = await _context.Columns
                .IgnoreQueryFilters()
                .Where(col => col.Board.Project.WorkspaceId == workspace.Id && !col.IsDeleted)
                .ToListAsync(cancellationToken);

            var cards = await _context.Cards
                .IgnoreQueryFilters()
                .Where(c => c.Column.Board.Project.WorkspaceId == workspace.Id && !c.IsDeleted)
                .ToListAsync(cancellationToken);

            var cardIds = cards.Select(c => c.Id).ToList();
            var comments = cardIds.Count > 0
                ? await _context.CardComments
                    .IgnoreQueryFilters()
                    .Where(cc => cardIds.Contains(cc.CardId) && !cc.IsDeleted)
                    .ToListAsync(cancellationToken)
                : new List<CardComment>();

            foreach (var entity in comments.Cast<ISoftDelete>()
                .Concat(cards)
                .Concat(columns)
                .Concat(sprints)
                .Concat(boards)
                .Concat(projects))
            {
                entity.IsDeleted = true;
                entity.DeletedAt = now;
            }

            workspace.IsDeleted = true;
            workspace.DeletedAt = now;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
