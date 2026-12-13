using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Models;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaces
{
    public class GetAdminWorkspacesQuery : IRequest<PagedResult<AdminWorkspaceDto>>
    {
        public string? Search { get; set; }
        public bool IsDeleted { get; set; } = false;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
