using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminBoardInspect
{
    public class GetAdminBoardInspectQueryHandler : IRequestHandler<GetAdminBoardInspectQuery, AdminBoardInspectDto>
    {
        private readonly IApplicationDbContext _context;

        public GetAdminBoardInspectQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminBoardInspectDto> Handle(GetAdminBoardInspectQuery request, CancellationToken cancellationToken)
        {
            var board = await _context.Boards
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(b => b.Id == request.BoardId)
                .Select(b => new
                {
                    b.Id,
                    b.Title,
                    b.Slug,
                    Type = b.Type.ToString(),
                    b.ProjectId,
                    ProjectName = b.Project.Name,
                    ProjectKey = b.Project.ProjectKey,
                    WorkspaceId = b.Project.WorkspaceId,
                    WorkspaceName = b.Project.Workspace.Name,
                    b.IsDeleted,
                    b.DeletedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Bảng công việc không tồn tại.");

            var boardDeletedAt = board.DeletedAt;

            var columnsQuery = board.IsDeleted
                ? _context.Columns.IgnoreQueryFilters().AsNoTracking()
                    .Where(col => col.BoardId == board.Id && col.IsDeleted && col.DeletedAt == boardDeletedAt)
                : _context.Columns.AsNoTracking()
                    .Where(col => col.BoardId == board.Id);

            var columns = await columnsQuery
                .OrderBy(col => col.Position)
                .Select(col => new AdminInspectColumnDto
                {
                    Id = col.Id,
                    Title = col.Title,
                    Position = col.Position,
                    IsDoneColumn = col.IsDoneColumn,
                    Cards = col.Cards
                        .Where(c => board.IsDeleted ? (c.IsDeleted && c.DeletedAt == boardDeletedAt) : !c.IsDeleted)
                        .OrderBy(c => c.Position)
                        .Select(c => new AdminInspectCardDto
                        {
                            Id = c.Id,
                            Title = c.Title,
                            Description = c.Description,
                            Position = c.Position,
                            Type = c.Type.ToString(),
                            Priority = c.Priority.ToString(),
                            StoryPoints = c.StoryPoints,
                            StartDate = c.StartDate,
                            DueDate = c.DueDate,
                            IsCompleted = c.IsCompleted || col.IsDoneColumn,
                            CompletedAt = c.CompletedAt,
                            AssigneeName = c.Assignee != null ? c.Assignee.Username : null,
                            ReporterName = c.Reporter != null ? c.Reporter.Username : string.Empty,
                            SprintName = c.Sprint != null ? c.Sprint.Name : null,
                            CommentsCount = c.Comments.Count(cm => board.IsDeleted ? (cm.IsDeleted && cm.DeletedAt == boardDeletedAt) : !cm.IsDeleted),
                            CreatedAt = c.CreatedAt
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            return new AdminBoardInspectDto
            {
                Id = board.Id,
                Title = board.Title,
                Slug = board.Slug,
                Type = board.Type,
                ProjectId = board.ProjectId,
                ProjectName = board.ProjectName,
                ProjectKey = board.ProjectKey,
                WorkspaceId = board.WorkspaceId,
                WorkspaceName = board.WorkspaceName,
                IsDeleted = board.IsDeleted,
                Columns = columns
            };
        }
    }
}
