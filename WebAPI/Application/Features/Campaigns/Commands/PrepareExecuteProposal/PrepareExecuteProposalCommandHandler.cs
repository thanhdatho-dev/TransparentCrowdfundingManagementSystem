using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareExecuteProposal
{
    public class PrepareExecuteProposalCommandHandler : IRequestHandler<PrepareExecuteProposalCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareExecuteProposalCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareExecuteProposalCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            return _txBuilder.BuildExecuteProposal(campaign.ChainId, campaign.OnChainAddress);
        }
    }
}
