using MediatR;

namespace DATN_BE.Modules.Identity.Application.Commands.RevokeUserSessions
{
    public class RevokeUserSessionsCommand : IRequest<int>
    {
        public Guid UserId { get; set; }
    }
}
