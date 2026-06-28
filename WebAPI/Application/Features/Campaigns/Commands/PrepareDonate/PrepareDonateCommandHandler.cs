using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareDonate
{
    public class PrepareDonateCommandHandler : IRequestHandler<PrepareDonateCommand, PrepareDonateResultDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly IChainQueryService _chain;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareDonateCommandHandler(IUnitOfWork uow, IChainQueryService chain, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _chain = chain;
            _txBuilder = txBuilder;
        }

        public async Task<PrepareDonateResultDto> Handle(PrepareDonateCommand request, CancellationToken ct)
        {
            var campaign = request.CampaignAddress.ToLowerInvariant();
            var donor = request.DonorAddress.ToLowerInvariant();
            var amount = BigInteger.Parse(request.Amount); // validator guarantees parse + positivity

            // Resolve the campaign's chain — the on-chain reads + the built tx must target it (not just
            // the primary chain), since a clone lives on exactly one network.
            var record = await _uow.Campaigns.GetByAddressAsync(campaign, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);
            if (string.IsNullOrEmpty(record.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);
            var chainId = record.ChainId;

            // 0. The creator may not donate to their own campaign. Mirrors the on-chain
            //    CreatorCannotDonate guard so the user gets a clear business message here
            //    instead of paying gas for a doomed tx. Anti self-funding / money-laundering.
            if (donor == record.CreatorWalletAddress)
                throw new BusinessRuleViolationException(
                    "Người tạo chiến dịch không thể quyên góp cho dự án của chính mình.", ErrorCodes.CreatorCannotDonate);

            // 1. Min donation (1 USDT).
            if (amount < OnChainConstants.MinDonation)
                throw new BusinessRuleViolationException(
                    "Số tiền quyên góp tối thiểu là 1 USDT.", ErrorCodes.DonationBelowMinimum);

            // 2. Campaign must be in FUNDING (donations freeze once it auto-activates).
            //    Note: the on-chain state is authoritative; reading it avoids a doomed tx.
            var state = await _chain.GetCampaignStateAsync(chainId, campaign, ct);
            if (state != CampaignState.FUNDING)
                throw new BusinessRuleViolationException(
                    "Chiến dịch hiện không nhận quyên góp.", ErrorCodes.NotInFundingState);

            // 3. Donor must hold enough USDT — a failed transferFrom would revert the donate.
            var balance = await _chain.GetUsdtBalanceAsync(chainId, donor, ct);
            if (balance < amount)
                throw new BusinessRuleViolationException(
                    "Số dư USDT không đủ để quyên góp.", ErrorCodes.InsufficientBalance);

            // 4. Two-step ERC20 flow: include an approve tx only if allowance is short.
            var allowance = await _chain.GetAllowanceAsync(chainId, donor, campaign, ct);
            var needsApproval = allowance < amount;

            return new PrepareDonateResultDto
            {
                NeedsApproval = needsApproval,
                Approve = needsApproval ? _txBuilder.BuildApprove(chainId, campaign, amount) : null,
                Donate = _txBuilder.BuildDonate(chainId, campaign, amount),
                Amount = amount.ToString()
            };
        }
    }
}
