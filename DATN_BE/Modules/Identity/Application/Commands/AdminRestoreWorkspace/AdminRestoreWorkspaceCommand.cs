using DATN_BE.Modules.Identity.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminRestoreWorkspace
{
    public class AdminRestoreWorkspaceCommand : IRequest<AdminWorkspaceDto>
    {
        public Guid WorkspaceId { get; set; }
    }
}
