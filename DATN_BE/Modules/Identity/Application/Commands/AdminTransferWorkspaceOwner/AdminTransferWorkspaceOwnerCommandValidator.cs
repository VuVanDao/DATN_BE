using FluentValidation;

namespace DATN_BE.Modules.Identity.Application.Commands.AdminTransferWorkspaceOwner
{
    public class AdminTransferWorkspaceOwnerCommandValidator : AbstractValidator<AdminTransferWorkspaceOwnerCommand>
    {
        public AdminTransferWorkspaceOwnerCommandValidator()
        {
            RuleFor(x => x.NewOwnerId)
                .NotEmpty().WithMessage("Vui lòng chọn chủ sở hữu mới hợp lệ.");
        }
    }
}
