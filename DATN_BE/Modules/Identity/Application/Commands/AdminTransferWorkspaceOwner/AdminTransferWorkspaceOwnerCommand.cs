using System.Text.Json.Serialization;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminTransferWorkspaceOwner
{
    public class AdminTransferWorkspaceOwnerCommand : IRequest<bool>
    {
        [JsonIgnore]
        public Guid WorkspaceId { get; set; }
        public Guid NewOwnerId { get; set; }
    }
}
