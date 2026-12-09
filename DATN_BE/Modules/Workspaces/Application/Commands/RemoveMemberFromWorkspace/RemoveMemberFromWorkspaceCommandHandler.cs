using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Workspaces.Application.Commands.RemoveMemberFromProject
{
    public class RemoveMemberFromWorkspaceCommandHandler : IRequestHandler<RemoveMemberFromWorkspaceCommand, string>
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;
        public RemoveMemberFromWorkspaceCommandHandler(IApplicationDbContext context, ICurrentUserService currentUserService)
        {
            _context = context;
            _currentUserService = currentUserService;
        }
        public async Task<string> Handle(RemoveMemberFromWorkspaceCommand request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUserService.UserId
                ?? throw new UnauthorizedException("Bạn cần đăng nhập để thực hiện hành động này");
            var workspace = await _context.Workspaces
                .Where(w => w.Id == request.WorkspaceId && (w.OwnerId == currentUserId || w.Members.Any(m => m.UserId == currentUserId)))
                .FirstOrDefaultAsync( cancellationToken)
                ?? throw new NotFoundException("Workspace này không tồn tại hoặc bạn không có quyền truy cập");

            var isOwner = workspace.OwnerId == currentUserId;
            var isSelfLeave = request.MemberId == currentUserId;

            if (!isOwner && !isSelfLeave )
            {
                throw new ForbiddenException("Bạn không có quyền xoá thành viên khỏi Workspace này");
            }

            if (request.MemberId == workspace.OwnerId)
            {
                throw new BadRequestException("Chủ sở hữu không thể bị xoá khỏi Workspace. Vui lòng chuyển giao quyền sở hữu hoặc xoá Workspace");
            }

            var targetMember = await _context.WorkspaceMembers
                .FirstOrDefaultAsync(wm => wm.WorkspaceId == request.WorkspaceId && wm.UserId == request.MemberId, cancellationToken)
                ?? throw new NotFoundException("Thành viên không tồn tại trong Workspace này");

            // Chặn nếu thành viên đang là Trưởng dự án ở bất kỳ project nào trong Workspace
            // trả về tên các project
            var leaderProjectNames = await _context.ProjectMembers
                .Where(pm => pm.UserId == request.MemberId
                          && pm.Project.WorkspaceId == request.WorkspaceId
                          && pm.Role.Name == RoleConstants.ProjectLeader)
                .Select(pm => pm.Project.Name)
                .ToListAsync(cancellationToken);
            if (leaderProjectNames.Count > 0)
            {
                throw new BadRequestException(
                    $"Thành viên này đang là Trưởng dự án ở: {string.Join(", ", leaderProjectNames)}. " +
                    "Vui lòng chuyển giao vai trò Trưởng dự án trước khi xoá khỏi Workspace");
            }

            var ListOfParticipatingMemberProjects = await _context.ProjectMembers
                .Where(pm => pm.UserId == request.MemberId && pm.Project.WorkspaceId == request.WorkspaceId)
                .ToListAsync(cancellationToken);
            _context.ProjectMembers.RemoveRange(ListOfParticipatingMemberProjects);

   
            var cardsAssignedToMember = await _context.Cards
               .Where(c => c.Column.Board.Project.WorkspaceId == request.WorkspaceId && c.AssigneeId == request.MemberId)
               .ToListAsync(cancellationToken);

            foreach (var card in cardsAssignedToMember)
            {
                card.AssigneeId = null;
            }
            
            // 9. Xoá các tuỳ chọn bảng (đã xem gần đây / đã ghim) của thành viên trong Workspace này
            var workspaceBoardIds = await _context.Boards
                .IgnoreQueryFilters()
                .Where(b => b.Project.WorkspaceId == request.WorkspaceId)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);

            if (workspaceBoardIds.Count > 0)
            {
                var boardPreferences = await _context.UserBoardPreferences
                    .Where(ubp => ubp.UserId == request.MemberId && workspaceBoardIds.Contains(ubp.BoardId))
                    .ToListAsync(cancellationToken);

                if (boardPreferences.Count > 0)
                {
                    _context.UserBoardPreferences.RemoveRange(boardPreferences);
                }
            }

            _context.WorkspaceMembers.Remove(targetMember);

            await _context.SaveChangesAsync(cancellationToken);

            return isSelfLeave
                ? "Rời khỏi workspace thành công"
                : "Xoá thành viên khỏi Workspace thành công.";
        }
    }
}