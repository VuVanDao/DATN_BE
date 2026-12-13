using MediatR;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminDeleteWorkspace
{
    public class AdminDeleteWorkspaceCommand : IRequest<bool>
    {
        public Guid WorkspaceId { get; set; }
    }
}
