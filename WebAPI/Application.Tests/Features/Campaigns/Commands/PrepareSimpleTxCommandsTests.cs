using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Features.Campaigns.Commands.PrepareCreatorFee;
using Application.Features.Campaigns.Commands.PrepareExecuteProposal;
using Application.Features.Campaigns.Commands.PrepareSyncState;
using Application.Features.Campaigns.Commands.PrepareWithdraw;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands
{
    /// <summary>Covers the thin owns-or-onchain-gated prepare-* commands that just delegate to the tx builder.</summary>
    public class PrepareSimpleTxCommandsTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ITransactionBuilder> _tx = new();

        public PrepareSimpleTxCommandsTests()
        {
            _tx.Setup(x => x.BuildExecuteProposal(It.IsAny<int>(), It.IsAny<string>())).Returns(new PreparedTransactionDto());
            _tx.Setup(x => x.BuildSyncState(It.IsAny<int>(), It.IsAny<string>())).Returns(new PreparedTransactionDto());
            _tx.Setup(x => x.BuildWithdrawCreatorFee(It.IsAny<int>(), It.IsAny<string>())).Returns(new PreparedTransactionDto());
            _tx.Setup(x => x.BuildWithdraw(It.IsAny<int>(), It.IsAny<string>())).Returns(new PreparedTransactionDto());
        }

        // ---- PrepareExecuteProposal ----

        [Fact]
        public async Task ExecuteProposal_Approved_BuildsTx()
        {
            var campaign = CampaignBuilder.Active();
            var approved = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), "[]");
            approved.SetState(ProposalState.APPROVED);
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(approved);
            var sut = new PrepareExecuteProposalCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareExecuteProposalCommand(CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            _tx.Verify(x => x.BuildExecuteProposal(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
        }

        [Fact]
        public async Task ExecuteProposal_AlreadyExecuted_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Active();
            var executed = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), "[]");
            executed.SetState(ProposalState.EXECUTED);
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(executed);
            var sut = new PrepareExecuteProposalCommandHandler(_uow.Object, _tx.Object);

            var act = () => sut.Handle(new PrepareExecuteProposalCommand(CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task ExecuteProposal_StillVoting_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Active();
            var voting = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]"); // window open
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(voting);
            var sut = new PrepareExecuteProposalCommandHandler(_uow.Object, _tx.Object);

            var act = () => sut.Handle(new PrepareExecuteProposalCommand(CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task ExecuteProposal_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareExecuteProposalCommandHandler(_uow.Object, _tx.Object);

            var act = () => sut.Handle(new PrepareExecuteProposalCommand(CampaignBuilder.Clone, "0x9999999999999999999999999999999999999999"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }

        // ---- PrepareCreatorFee ----

        [Fact]
        public async Task CreatorFee_Owner_BuildsTx()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareCreatorFeeCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareCreatorFeeCommand(CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            _tx.Verify(x => x.BuildWithdrawCreatorFee(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
        }

        // ---- PrepareSyncState (any caller) ----

        [Fact]
        public async Task SyncState_OnChainCampaign_BuildsTx()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareSyncStateCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareSyncStateCommand(CampaignBuilder.Clone), CancellationToken.None);

            _tx.Verify(x => x.BuildSyncState(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
        }

        [Fact]
        public async Task SyncState_NotOnChain_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Verified(); // VERIFIED but never linked → no OnChainAddress
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareSyncStateCommandHandler(_uow.Object, _tx.Object);

            var act = () => sut.Handle(new PrepareSyncStateCommand("0xnope"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        // ---- PrepareWithdraw (any verified wallet) ----

        [Fact]
        public async Task Withdraw_RefundableState_BuildsTx()
        {
            var campaign = CampaignBuilder.Published();
            campaign.IndexStateChange(CampaignState.FAIL, 0, null, 1); // failed → donors may reclaim
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareWithdrawCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareWithdrawCommand(CampaignBuilder.Clone, CampaignBuilder.Donor), CancellationToken.None);

            _tx.Verify(x => x.BuildWithdraw(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
        }

        [Fact]
        public async Task Withdraw_NotRefundableState_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published(); // FUNDING — nothing to refund
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareWithdrawCommandHandler(_uow.Object, _tx.Object);

            var act = () => sut.Handle(new PrepareWithdrawCommand(CampaignBuilder.Clone, CampaignBuilder.Donor), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }
    }
}
