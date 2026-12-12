using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Models;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminLoginHistories
{
    public class GetAdminLoginHistoriesQuery : IRequest<PagedResult<AdminLoginHistoryDto>>
    {
        public string? Search { get; set; }
        public bool? IsSuccess { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }
}
