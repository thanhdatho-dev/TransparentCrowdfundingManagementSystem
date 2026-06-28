using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.BanCampaign
{
    public class BanCampaignCommandHandler : IRequestHandler<BanCampaignCommand, OwnerTxResultDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly IOwnerTransactionService _owner;

        public BanCampaignCommandHandler(IUnitOfWork uow, IOwnerTransactionService owner)
        {
            _uow = uow;
            _owner = owner;
        }

        public async Task<OwnerTxResultDto> Handle(BanCampaignCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException(
                    "Chiến dịch chưa được phát hành on-chain nên không thể cấm.", ErrorCodes.InvalidCampaignStatus);

            // Owner-signed write. Persist the idempotency marker first so the auto-ban
            // worker won't re-fire the same ban.
            campaign.MarkBanned();
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            var txHash = await _owner.BanCampaignAsync(campaign.ChainId, campaign.OnChainAddress, ct);
            return new OwnerTxResultDto { TxHash = txHash };
        }
    }
}
