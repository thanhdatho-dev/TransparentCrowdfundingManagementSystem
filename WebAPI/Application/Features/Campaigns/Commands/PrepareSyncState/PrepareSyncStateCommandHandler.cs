using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareSyncState
{
    public class PrepareSyncStateCommandHandler : IRequestHandler<PrepareSyncStateCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareSyncStateCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareSyncStateCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            return _txBuilder.BuildSyncState(campaign.ChainId, campaign.OnChainAddress);
        }
    }
}
