using DATN_BE.Modules.Identity.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminOverview
{
    public class GetAdminOverviewQuery : IRequest<AdminOverviewDto>
    {
    }
}
