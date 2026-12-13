using DATN_BE.Modules.Identity.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaceDetail
{
    public class GetAdminWorkspaceDetailQuery : IRequest<AdminWorkspaceDetailDto>
    {
        public Guid WorkspaceId { get; set; }

        public GetAdminWorkspaceDetailQuery(Guid workspaceId)
        {
            WorkspaceId = workspaceId;
        }
    }
}
