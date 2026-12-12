using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Shared.Application.Interfaces;
using DATN_BE.Shared.Application.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminLoginHistories
{
    public class GetAdminLoginHistoriesQueryHandler : IRequestHandler<GetAdminLoginHistoriesQuery, PagedResult<AdminLoginHistoryDto>>
    {
        private readonly IApplicationDbContext _context;

        public GetAdminLoginHistoriesQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminLoginHistoryDto>> Handle(GetAdminLoginHistoriesQuery request, CancellationToken cancellationToken)
        {
            var query = _context.LoginHistories.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim().ToLower();
                query = query.Where(l =>
                    l.EmailAttempted.ToLower().Contains(search) ||
                    (l.User != null && l.User.Username.ToLower().Contains(search)));
            }

            if (request.IsSuccess.HasValue)
            {
                query = query.Where(l => l.IsSuccess == request.IsSuccess.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var pageIndex = request.PageIndex < 1 ? 1 : request.PageIndex;
            var pageSize = request.PageSize < 1 ? 15 : (request.PageSize > 100 ? 100 : request.PageSize);

            var items = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new AdminLoginHistoryDto
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    Username = l.User != null ? l.User.Username : null,
                    EmailAttempted = l.EmailAttempted,
                    IpAddress = l.IpAddress,
                    UserAgent = l.UserAgent,
                    IsSuccess = l.IsSuccess,
                    FailureReason = l.FailureReason,
                    CreatedAt = l.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<AdminLoginHistoryDto>(items, totalCount, pageIndex, pageSize);
        }
    }
}
