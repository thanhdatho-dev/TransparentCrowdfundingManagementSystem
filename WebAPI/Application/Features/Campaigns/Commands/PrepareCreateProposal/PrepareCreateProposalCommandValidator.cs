using System.Numerics;
using FluentValidation;

namespace Application.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandValidator : AbstractValidator<PrepareCreateProposalCommand>
    {
        public PrepareCreateProposalCommandValidator()
        {
            RuleFor(x => x.IpfsCids).NotEmpty().WithMessage("Cần ít nhất một tài liệu minh chứng (IPFS CID).");
            RuleForEach(x => x.IpfsCids).NotEmpty();
            RuleFor(x => x.Amount)
                .Must(v => BigInteger.TryParse(v, out var a) && a > BigInteger.Zero)
                .WithMessage("Số tiền phải là số nguyên dương.");
            RuleFor(x => x.EndAt)
                .Must(end => end.ToUniversalTime() >= DateTime.UtcNow.AddHours(24))
                .WithMessage("Thời gian bỏ phiếu cho đề xuất chi tiêu phải kéo dài ít nhất 24 giờ.");
        }
    }
}
