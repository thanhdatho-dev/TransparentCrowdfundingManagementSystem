using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareWithdraw
{
    public class PrepareWithdrawCommandHandler : IRequestHandler<PrepareWithdrawCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareWithdrawCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareWithdrawCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            // Contract's onlyRefundable: donors can reclaim only when the campaign FAILed, EXPIRED, or was
            // BANNED. Anything else (FUNDING/ACTIVE/COMPLETED) has no refund and would revert.
            if (campaign.ChainState is not (CampaignState.FAIL or CampaignState.BANNED or CampaignState.EXPIRED))
                throw new BusinessRuleViolationException(
                    "Chiến dịch chưa ở trạng thái cho phép hoàn tiền (chỉ khi thất bại, hết hạn hoặc bị cấm).",
                    ErrorCodes.InvalidCampaignStatus);

            return _txBuilder.BuildWithdraw(campaign.ChainId, campaign.OnChainAddress);
        }
    }
}
