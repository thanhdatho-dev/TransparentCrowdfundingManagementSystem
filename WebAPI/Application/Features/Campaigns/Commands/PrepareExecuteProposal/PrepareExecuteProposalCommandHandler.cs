using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Enums;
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

            var proposal = await _uow.Proposals.GetCurrentByCampaignAsync(campaign.Id, ct)
                ?? throw new BusinessRuleViolationException("Chưa có đề xuất chi tiêu nào để giải ngân.", ErrorCodes.InvalidCampaignStatus);

            // Contract's executeProposal requires the proposal to be APPROVED. Use the EFFECTIVE state
            // (mirrors _syncProposalState) so a proposal that just met quorum — but whose raw cached state
            // is still VOTING — is recognised as APPROVED, while VOTING/FAIL/EXECUTED are rejected up front.
            var state = proposal.EffectiveState(campaign.FundedAmount, campaign.QuorumPercent, DateTime.UtcNow);
            if (state == ProposalState.EXECUTED)
                throw new BusinessRuleViolationException("Đề xuất này đã được giải ngân.", ErrorCodes.InvalidCampaignStatus);
            if (state == ProposalState.FAIL)
                throw new BusinessRuleViolationException("Đề xuất không đạt đủ phiếu nên không thể giải ngân.", ErrorCodes.InvalidCampaignStatus);
            if (state == ProposalState.VOTING)
                throw new BusinessRuleViolationException("Đề xuất vẫn đang trong thời gian bỏ phiếu, chưa thể giải ngân.", ErrorCodes.InvalidCampaignStatus);

            return _txBuilder.BuildExecuteProposal(campaign.ChainId, campaign.OnChainAddress);
        }
    }
}
