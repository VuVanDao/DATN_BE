using System.Text.Json.Serialization;
using DATN_BE.Modules.Identity.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminUpdateWorkspace
{
    public class AdminUpdateWorkspaceCommand : IRequest<AdminWorkspaceDto>
    {
        [JsonIgnore]
        public Guid WorkspaceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
