using DATN_BE.Modules.Identity.Domain.Enum;
using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminTransferWorkspaceOwner
{
    public class AdminTransferWorkspaceOwnerCommandHandler : IRequestHandler<AdminTransferWorkspaceOwnerCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public AdminTransferWorkspaceOwnerCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(AdminTransferWorkspaceOwnerCommand request, CancellationToken cancellationToken)
        {
            var workspace = await _context.Workspaces
                .Include(w => w.Members)
                .FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy không gian làm việc đang hoạt động.");

            if (workspace.OwnerId == request.NewOwnerId)
            {
                throw new BadRequestException("Người dùng này hiện đã là chủ sở hữu của không gian làm việc.");
            }

            var newOwner = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == request.NewOwnerId && u.IsActive, cancellationToken)
                ?? throw new BadRequestException("Người dùng được chọn không tồn tại hoặc đang bị khóa.");

            var newOwnerMembership = workspace.Members.FirstOrDefault(m => m.UserId == newOwner.Id)
                ?? throw new BadRequestException("Chỉ có thể chuyển quyền sở hữu cho thành viên hiện có của không gian làm việc.");

            var ownerRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Scope == RoleScope.Workspace && r.Name == RoleConstants.WorkspaceOwner, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy vai trò WorkspaceOwner.");

            var memberRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Scope == RoleScope.Workspace && r.Name == RoleConstants.WorkspaceMember, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy vai trò WorkspaceMember.");

            // Hạ quyền chủ sở hữu cũ xuống WorkspaceMember (nếu còn nằm trong bảng WorkspaceMembers)
            var oldOwnerMembership = workspace.Members.FirstOrDefault(m => m.UserId == workspace.OwnerId);
            if (oldOwnerMembership != null)
            {
                oldOwnerMembership.RoleId = memberRole.Id;
            }

            // Nâng quyền thành viên mới lên WorkspaceOwner và cập nhật OwnerId
            newOwnerMembership.RoleId = ownerRole.Id;
            workspace.OwnerId = newOwner.Id;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
