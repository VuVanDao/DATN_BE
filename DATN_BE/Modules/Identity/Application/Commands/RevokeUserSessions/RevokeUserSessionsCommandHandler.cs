using DATN_BE.Shared.Application.Exceptions;
using DATN_BE.Shared.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Commands.RevokeUserSessions
{
    public class RevokeUserSessionsCommandHandler : IRequestHandler<RevokeUserSessionsCommand, int>
    {
        private readonly IApplicationDbContext _context;

        public RevokeUserSessionsCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(RevokeUserSessionsCommand request, CancellationToken cancellationToken)
        {
            var userExists = await _context.Users.AnyAsync(u => u.Id == request.UserId, cancellationToken);
            if (!userExists)
            {
                throw new NotFoundException("Không tìm thấy người dùng.");
            }

            var now = DateTimeOffset.UtcNow;
            var activeTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == request.UserId && rt.RevokedAt == null && rt.ExpiresAt > now)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
                token.ReasonRevoked = "Thu hồi phiên đăng nhập bởi quản trị viên hệ thống.";
            }

            if (activeTokens.Count > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            return activeTokens.Count;
        }
    }
}
