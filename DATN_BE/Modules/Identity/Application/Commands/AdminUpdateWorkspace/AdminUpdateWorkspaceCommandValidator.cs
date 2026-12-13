using FluentValidation;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminUpdateWorkspace
{
    public class AdminUpdateWorkspaceCommandValidator : AbstractValidator<AdminUpdateWorkspaceCommand>
    {
        public AdminUpdateWorkspaceCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên không gian làm việc không được để trống.")
                .MaximumLength(100).WithMessage("Tên không gian làm việc không được vượt quá 100 ký tự.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự.")
                .When(x => x.Description != null);
        }
    }
}
