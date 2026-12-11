using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;

namespace DATN_BE.Modules.ProjectManagement.Application.Queries.GetProjectProductivity
{
    public class GetProjectProductivityQueryValidator : AbstractValidator<GetProjectProductivityQuery>
    {
        public GetProjectProductivityQueryValidator ()
        {
             RuleFor(x => x.ProjectId)
                .NotEmpty()
                .WithMessage("ProjectId không được để trống.");

            RuleFor(x => x)
                .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
                .WithMessage("Ngày bắt đầu (FromDate) phải nhỏ hơn hoặc bằng ngày kết thúc (ToDate).");

            RuleFor(x => x)
                .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || (x.ToDate.Value - x.FromDate.Value).TotalDays <= 366)
                .WithMessage("Khoảng thời gian thống kê tối đa là 366 ngày.");
        }
    }
}