using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Features.Campaigns.Commands.PrepareCreatorFee;
using Application.Features.Campaigns.Commands.PrepareExecuteProposal;
using Application.Features.Campaigns.Commands.PrepareSyncState;
using Application.Features.Campaigns.Commands.PrepareWithdraw;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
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
        public async Task ExecuteProposal_Owner_BuildsTx()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareExecuteProposalCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareExecuteProposalCommand(CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            _tx.Verify(x => x.BuildExecuteProposal(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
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
        public async Task Withdraw_OnChainCampaign_BuildsTx()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new PrepareWithdrawCommandHandler(_uow.Object, _tx.Object);

            await sut.Handle(new PrepareWithdrawCommand(CampaignBuilder.Clone, CampaignBuilder.Donor), CancellationToken.None);

            _tx.Verify(x => x.BuildWithdraw(campaign.ChainId, campaign.OnChainAddress!), Times.Once);
        }
    }
}
