using System.Numerics;
using System.Text;
using Application.Common;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandHandler : IRequestHandler<PrepareCreateProposalCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareCreateProposalCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareCreateProposalCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            // Contract requires CampaignState.ACTIVE (only reached once the funding target is hit).
            if (campaign.ChainState != CampaignState.ACTIVE)
                throw new BusinessRuleViolationException(
                    "Chiến dịch chưa đạt mục tiêu (chưa ở trạng thái hoạt động) nên chưa thể tạo đề xuất chi tiêu.",
                    ErrorCodes.InvalidCampaignStatus);

            // Contract blocks a new proposal while the latest is still VOTING or APPROVED-but-unexecuted.
            // Use the EFFECTIVE state (mirrors _syncProposalState) — the raw cached state is lazy, so a
            // proposal past its deadline still reads VOTING until an on-chain sync and would wrongly block.
            var latest = await _uow.Proposals.GetCurrentByCampaignAsync(campaign.Id, ct);
            var latestState = latest?.EffectiveState(campaign.FundedAmount, campaign.QuorumPercent, DateTime.UtcNow);
            if (latestState is ProposalState.VOTING or ProposalState.APPROVED)
                throw new BusinessRuleViolationException(
                    "Đề xuất hiện tại vẫn đang được bỏ phiếu hoặc chờ giải ngân. Hãy hoàn tất nó trước khi tạo đề xuất mới.",
                    ErrorCodes.InvalidCampaignStatus);

            var amount = BigInteger.Parse(request.Amount); // validator guarantees positive integer

            // Mirror the contract's per-campaign withdraw bounds: percentages of fundedAmount (the raised
            // total, frozen once ACTIVE), resolved from the campaign's charity category + fund-size tier.
            // The first proposal uses the tighter first-max; subsequent ones the standard max; floor = min.
            var basis = campaign.FundedAmount > BigInteger.Zero ? campaign.FundedAmount : campaign.FundingTarget;
            var policy = WithdrawPolicyTable.For(campaign.Category, campaign.FundingTarget);
            // First-tranche cap applies until the first disbursement (mirrors the contract's spentAmount
            // gate) — a failed proposal spends nothing, so it doesn't consume the first-proposal allowance.
            var isFirst = campaign.SpentAmount == BigInteger.Zero;
            var maxPercent = isFirst ? policy.FirstMaxPct : policy.MaxPct;
            var min = basis * policy.MinPct / 100;
            var max = basis * maxPercent / 100;
            if (amount < min || amount > max)
                throw new BusinessRuleViolationException(
                    $"Số tiền đề xuất phải nằm trong khoảng {policy.MinPct}%–{maxPercent}% số tiền đã gây quỹ"
                    + (isFirst ? $" (đề xuất đầu tiên giới hạn ở {policy.FirstMaxPct}%)." : "."),
                    ErrorCodes.InvalidAmount);

            var cids = request.IpfsCids.Select(c => (byte[])Encoding.UTF8.GetBytes(c)).ToList();
            var endAtUnix = (BigInteger)new DateTimeOffset(request.EndAt.ToUniversalTime(), TimeSpan.Zero).ToUnixTimeSeconds();

            return _txBuilder.BuildCreateProposal(campaign.ChainId, campaign.OnChainAddress, cids, amount, endAtUnix);
        }
    }
}
