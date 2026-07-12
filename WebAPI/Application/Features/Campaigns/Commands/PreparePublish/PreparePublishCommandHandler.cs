using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PreparePublish
{
    public class PreparePublishCommandHandler : IRequestHandler<PreparePublishCommand, PreparedTxResultDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly IChainQueryService _chain;
        private readonly ITransactionBuilder _txBuilder;

        public PreparePublishCommandHandler(IUnitOfWork uow, IChainQueryService chain, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _chain = chain;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTxResultDto> Handle(PreparePublishCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdAsync(request.DraftId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            if (campaign.Web2Status != CampaignWeb2Status.VERIFIED)
                throw new BusinessRuleViolationException(
                    "Chiến dịch cần được quản trị viên phê duyệt trước khi phát hành.", ErrorCodes.InvalidCampaignStatus);

            // Platform pulls a 5% deposit fee at publish; creator must approve it first.
            var platform = _txBuilder.PlatformAddress(request.ChainId);
            var fee = campaign.FundingTarget * 5 / 100;

            // The deposit transferFrom reverts the publish if the creator can't cover the fee — pre-check
            // the balance so a doomed tx never reaches the wallet (allowance alone isn't enough).
            var balance = await _chain.GetUsdtBalanceAsync(request.ChainId, request.CreatorWallet, ct);
            if (balance < fee)
                throw new BusinessRuleViolationException(
                    "Số dư USDT không đủ để trả phí đặt cọc 5% khi phát hành chiến dịch.", ErrorCodes.InsufficientBalance);

            var allowance = await _chain.GetAllowanceAsync(request.ChainId, request.CreatorWallet, platform, ct);
            var needsApproval = allowance < fee;

            var endAtUnix = (BigInteger)new DateTimeOffset(campaign.EndAt!.Value, TimeSpan.Zero).ToUnixTimeSeconds();

            // The on-chain publishCampaign takes the category so the platform can lock the matching
            // withdraw policy into the clone. Category ordinals match the CampaignCategory enum.
            return new PreparedTxResultDto
            {
                NeedsApproval = needsApproval,
                Approve = needsApproval ? _txBuilder.BuildApprove(request.ChainId, platform, fee) : null,
                Transaction = _txBuilder.BuildPublish(request.ChainId, campaign.FundingTarget, endAtUnix, (byte)campaign.Category)
            };
        }
    }
}
