using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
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

            // Contract only accepts votes while the proposal is VOTING (reverts NotInRightProposalState
            // once it resolves to APPROVED/FAIL/EXECUTED). Use the EFFECTIVE state (mirrors _syncProposalState)
            // so a proposal past its deadline — whose raw cached state is still VOTING — is correctly rejected,
            // avoiding a doomed vote tx.
            if (proposal.EffectiveState(campaign.FundedAmount, campaign.QuorumPercent, DateTime.UtcNow) != ProposalState.VOTING)
                throw new BusinessRuleViolationException("Đề xuất này đã kết thúc bỏ phiếu.", ErrorCodes.InvalidCampaignStatus);

            if (await _uow.Proposals.HasVotedAsync(proposal.Id, request.VoterWallet, ct))
                throw new BusinessRuleViolationException("Bạn đã bỏ phiếu cho đề xuất này rồi.", ErrorCodes.AlreadyExists);

            return _txBuilder.BuildVote(campaign.ChainId, campaign.OnChainAddress, request.IsFor);
        }
    }
}
