using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareVote
{
    public class PrepareVoteCommandHandler : IRequestHandler<PrepareVoteCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareVoteCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareVoteCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            var proposal = await _uow.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, request.OnChainProposalId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy đề xuất chi tiêu.", ErrorCodes.NotFound);

            if (await _uow.Proposals.HasVotedAsync(proposal.Id, request.VoterWallet, ct))
                throw new BusinessRuleViolationException("Bạn đã bỏ phiếu cho đề xuất này rồi.", ErrorCodes.AlreadyExists);

            return _txBuilder.BuildVote(campaign.ChainId, campaign.OnChainAddress, request.IsFor);
        }
    }
}
