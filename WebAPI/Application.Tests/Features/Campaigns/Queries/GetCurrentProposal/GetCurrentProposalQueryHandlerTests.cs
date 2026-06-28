using Application.Features.Campaigns.Queries.GetCurrentProposal;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetCurrentProposal
{
    public class GetCurrentProposalQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetCurrentProposalQueryHandler _sut;

        public GetCurrentProposalQueryHandlerTests() => _sut = new GetCurrentProposalQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_NoProposal_ReturnsNull()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Proposal?)null);

            var result = await _sut.Handle(new GetCurrentProposalQuery(CampaignBuilder.Clone), CancellationToken.None);

            result.Should().BeNull();
        }

        [Fact]
        public async Task Handle_HasProposal_MapsTally()
        {
            var campaign = CampaignBuilder.Published();
            var proposal = Proposal.Index(campaign.Id, 1, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(2), "[\"cid\"]");
            proposal.UpdateTally(70, 30);

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetCurrentByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(proposal);

            var result = await _sut.Handle(new GetCurrentProposalQuery(CampaignBuilder.Clone), CancellationToken.None);

            result.Should().NotBeNull();
            result!.OnChainProposalId.Should().Be(1);
            result.ForVotes.Should().Be("70");
            result.AgainstVotes.Should().Be("30");
            result.IpfsCids.Should().ContainSingle().Which.Should().Be("cid");
            result.QuorumPercent.Should().Be(campaign.QuorumPercent);
        }
    }
}
