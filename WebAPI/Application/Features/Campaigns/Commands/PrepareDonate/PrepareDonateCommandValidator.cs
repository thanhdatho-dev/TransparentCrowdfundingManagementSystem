using System.Numerics;
using Domain.ValueObjects;
using FluentValidation;

namespace Application.Features.Campaigns.Commands.PrepareDonate
{
    public class PrepareDonateCommandValidator : AbstractValidator<PrepareDonateCommand>
    {
        public PrepareDonateCommandValidator()
        {
            RuleFor(x => x.CampaignAddress)
                .Must(BeAnEthAddress).WithMessage("Địa chỉ ví chiến dịch không hợp lệ.");

            RuleFor(x => x.DonorAddress)
                .Must(BeAnEthAddress).WithMessage("Địa chỉ ví người ủng hộ không hợp lệ.");

            RuleFor(x => x.Amount)
                .Must(BeAPositiveInteger).WithMessage("Số tiền phải là số nguyên dương.");
        }

        private static bool BeAnEthAddress(string value) => WalletAddress.TryCreate(value, out _);

        private static bool BeAPositiveInteger(string value) =>
            BigInteger.TryParse(value, out var amount) && amount > BigInteger.Zero;
    }
}
