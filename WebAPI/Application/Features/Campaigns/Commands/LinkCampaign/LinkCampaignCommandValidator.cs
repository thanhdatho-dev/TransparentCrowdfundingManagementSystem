using Domain.ValueObjects;
using FluentValidation;

namespace Application.Features.Campaigns.Commands.LinkCampaign
{
    public class LinkCampaignCommandValidator : AbstractValidator<LinkCampaignCommand>
    {
        public LinkCampaignCommandValidator()
        {
            RuleFor(x => x.CloneAddress)
                .Must(v => WalletAddress.TryCreate(v, out _))
                .WithMessage("Địa chỉ ví không hợp lệ.");
        }
    }
}
