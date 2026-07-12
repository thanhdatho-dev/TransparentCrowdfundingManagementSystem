using Application.DTOs.Blockchain;
using Application.Features.Campaigns.Commands.PrepareVote;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.PrepareVote
{
    public class PrepareVoteCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ITransactionBuilder> _tx = new();
        private readonly PrepareVoteCommandHandler _sut;

        public PrepareVoteCommandHandlerTests()
        {
            _tx.Setup(x => x.BuildVote(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<bool>())).Returns(new PreparedTransactionDto());
            _sut = new PrepareVoteCommandHandler(_uow.Object, _tx.Object);
        }

        [Fact]
        public async Task Handle_NotVotedYet_BuildsVote()
        {
            var campaign = CampaignBuilder.Published();
            var proposal = Proposal.Index(campaign.Id, 1, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            proposal.Id = Guid.NewGuid();

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 1, It.IsAny<CancellationToken>())).ReturnsAsync(proposal);
            _uow.Setup(x => x.Proposals.HasVotedAsync(proposal.Id, CampaignBuilder.Donor, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await _sut.Handle(new PrepareVoteCommand(CampaignBuilder.Clone, 1, CampaignBuilder.Donor, true), CancellationToken.None);

            result.Should().NotBeNull();
            _tx.Verify(x => x.BuildVote(campaign.ChainId, campaign.OnChainAddress!, true), Times.Once);
        }

        [Fact]
        public async Task Handle_AlreadyVoted_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published();
            var proposal = Proposal.Index(campaign.Id, 1, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            proposal.Id = Guid.NewGuid();

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 1, It.IsAny<CancellationToken>())).ReturnsAsync(proposal);
            _uow.Setup(x => x.Proposals.HasVotedAsync(proposal.Id, CampaignBuilder.Donor, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var act = () => _sut.Handle(new PrepareVoteCommand(CampaignBuilder.Clone, 1, CampaignBuilder.Donor, true), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.AlreadyExists);
        }

        [Fact]
        public async Task Handle_ProposalNoLongerVoting_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published();
            var proposal = Proposal.Index(campaign.Id, 1, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            proposal.Id = Guid.NewGuid();
            proposal.SetState(ProposalState.APPROVED); // voting closed

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 1, It.IsAny<CancellationToken>())).ReturnsAsync(proposal);

            var act = () => _sut.Handle(new PrepareVoteCommand(CampaignBuilder.Clone, 1, CampaignBuilder.Donor, true), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task Handle_ProposalNotFound_Throws()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 5, It.IsAny<CancellationToken>())).ReturnsAsync((Proposal?)null);

            var act = () => _sut.Handle(new PrepareVoteCommand(CampaignBuilder.Clone, 5, CampaignBuilder.Donor, false), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
