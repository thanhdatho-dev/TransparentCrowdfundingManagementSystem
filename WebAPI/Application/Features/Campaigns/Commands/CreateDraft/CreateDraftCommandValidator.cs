using System.Numerics;
using Application.Common;
using Domain.Constants;
using FluentValidation;

namespace Application.Features.Campaigns.Commands.CreateDraft
{
    public class CreateDraftCommandValidator : AbstractValidator<CreateDraftCommand>
    {
        public CreateDraftCommandValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).NotEmpty().MaximumLength(8000);
            RuleFor(x => x.Category)
                .Must(c => CampaignCategoryCodes.TryParse(c) is not null)
                .WithMessage("Danh mục phải là một trong: y tế, giáo dục, cứu trợ thiên tai, cơ sở hạ tầng, hoàn cảnh khó khăn.");
            RuleFor(x => x.FundingTarget)
                .Must(v => BigInteger.TryParse(v, out var t) && t >= OnChainConstants.MinFundingTarget)
                .WithMessage("Mục tiêu gây quỹ tối thiểu là 100 USDT.");
            RuleFor(x => x.EndAt)
                .Must(BeWithinContractWindow)
                .WithMessage("Thời gian kết thúc phải cách hiện tại từ 24 giờ đến 90 ngày.");
            RuleFor(x => x.ChainId)
                .Must(OnChainConstants.IsSupportedChain)
                .WithMessage("Mạng lưới nhận quyên góp không được hỗ trợ.");
        }

        // Mirrors the platform's now+24h <= endAt <= now+90d constraint.
        private static bool BeWithinContractWindow(DateTime endAt)
        {
            var now = DateTime.UtcNow;
            var end = endAt.ToUniversalTime();
            return end >= now.AddHours(24) && end <= now.AddDays(90);
        }
    }
}
