using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Features.Campaigns.Commands.PrepareCreateProposal;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ITransactionBuilder> _tx = new();
        private readonly PrepareCreateProposalCommandHandler _sut;

        public PrepareCreateProposalCommandHandlerTests()
        {
            _tx.Setup(x => x.BuildCreateProposal(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<byte[]>>(), It.IsAny<BigInteger>(), It.IsAny<BigInteger>()))
                .Returns(new PreparedTransactionDto());
            // Default: no prior proposal (so it's treated as the first, and nothing is "still working").
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Proposal?)null);
            _sut = new PrepareCreateProposalCommandHandler(_uow.Object, _tx.Object);
        }

        private static PrepareCreateProposalCommand Cmd(string amount, string? creator = null) =>
            new(CampaignBuilder.Clone, creator ?? CampaignBuilder.Creator, ["cid1"], amount, DateTime.UtcNow.AddDays(2));

        [Fact]
        public async Task Handle_FirstProposalWithinTenPercent_BuildsProposal()
        {
            // Active() = Medical + 1000 USDT target → Small tier policy 5% / first 40% / sub 35%.
            var campaign = CampaignBuilder.Active(); // funded = 1000 USDT → first cap 5%..40% = 50..400
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (400 * OnChainConstants.OneUsdt).ToString(); // 40% — the Medical/Small first-proposal ceiling
            var result = await _sut.Handle(Cmd(amount), CancellationToken.None);

            result.Should().NotBeNull();
            _tx.Verify(x => x.BuildCreateProposal(campaign.ChainId, campaign.OnChainAddress!, It.IsAny<IReadOnlyList<byte[]>>(),
                400 * OnChainConstants.OneUsdt, It.IsAny<BigInteger>()), Times.Once);
        }

        [Fact]
        public async Task Handle_FirstProposalAboveFirstMax_ThrowsInvalidAmount()
        {
            var campaign = CampaignBuilder.Active();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (410 * OnChainConstants.OneUsdt).ToString(); // 41% — over the Medical/Small first-max (40%)
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_SubsequentProposalWithinMax_BuildsProposal()
        {
            var campaign = CampaignBuilder.Active();
            campaign.IndexSpending(1, 1); // something already disbursed → subsequent cap (35%)
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var prior = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            prior.SetState(ProposalState.EXECUTED); // resolved → not "still working"
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(prior);

            var amount = (350 * OnChainConstants.OneUsdt).ToString(); // 35% — the Medical/Small subsequent ceiling
            var result = await _sut.Handle(Cmd(amount), CancellationToken.None);

            result.Should().NotBeNull();
        }

        [Fact]
        public async Task Handle_SubsequentAboveMaxButUnderFirstMax_ThrowsInvalidAmount()
        {
            // 40% is fine for a FIRST proposal but not after a disbursement — the caps differ per position.
            var campaign = CampaignBuilder.Active();
            campaign.IndexSpending(1, 1); // something disbursed → subsequent cap applies
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var prior = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            prior.SetState(ProposalState.EXECUTED);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(prior);

            var amount = (400 * OnChainConstants.OneUsdt).ToString(); // 40% > subsequent max (35%)
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_FailedFirstProposal_StillUsesFirstMax()
        {
            // Nothing disbursed yet (SpentAmount == 0) though a prior proposal exists and FAILED → the next
            // proposal is still bound by the FIRST cap (40%), so 41% must be rejected (not the 35% sub-cap).
            var campaign = CampaignBuilder.Active();
            campaign.IndexProposalCreated(1); // a proposal exists...
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var failed = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), "[]");
            failed.SetState(ProposalState.FAIL); // ...but it failed (disbursed nothing)
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(failed);

            var amount = (410 * OnChainConstants.OneUsdt).ToString(); // 41% > first-max (40%)
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_AmountBelowMinFloor_ThrowsInvalidAmount()
        {
            var campaign = CampaignBuilder.Active();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (10 * OnChainConstants.OneUsdt).ToString(); // 1% — under the 5% Small-tier floor
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_LatestProposalStillWorking_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Active();
            campaign.IndexProposalCreated(1);
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var voting = Proposal.Index(campaign.Id, 0, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]"); // VOTING
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(voting);

            var act = () => _sut.Handle(Cmd((150 * OnChainConstants.OneUsdt).ToString()), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task Handle_CampaignNotActive_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published(); // linked but still FUNDING (target not reached)
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(Cmd((100 * OnChainConstants.OneUsdt).ToString()), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Active();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(Cmd((100 * OnChainConstants.OneUsdt).ToString(), "0x9999999999999999999999999999999999999999"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
