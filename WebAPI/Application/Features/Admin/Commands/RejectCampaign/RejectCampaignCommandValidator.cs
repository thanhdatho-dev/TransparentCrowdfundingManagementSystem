using FluentValidation;

namespace Application.Features.Admin.Commands.RejectCampaign
{
    public class RejectCampaignCommandValidator : AbstractValidator<RejectCampaignCommand>
    {
        public RejectCampaignCommandValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().WithMessage("Vui lòng nhập lý do từ chối.").MaximumLength(2000).WithMessage("Lý do từ chối không được vượt quá 2000 ký tự.");
        }
    }
}
