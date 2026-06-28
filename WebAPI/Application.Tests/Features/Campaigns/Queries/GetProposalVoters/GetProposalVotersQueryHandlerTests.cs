using Application.Features.Campaigns.Queries.GetProposalVoters;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetProposalVoters
{
    public class GetProposalVotersQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetProposalVotersQueryHandler _sut;

        public GetProposalVotersQueryHandlerTests() => _sut = new GetProposalVotersQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_SumsForAndAgainstWeights()
        {
            var campaign = CampaignBuilder.Published();
            var proposal = Proposal.Index(campaign.Id, 7, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[]");
            proposal.Id = Guid.NewGuid();

            IReadOnlyList<Vote> votes =
            [
                Vote.Index(proposal.Id, campaign.Id, "0xaa", true, 60, DateTime.UtcNow, "0x1"),
                Vote.Index(proposal.Id, campaign.Id, "0xbb", true, 10, DateTime.UtcNow, "0x2"),
                Vote.Index(proposal.Id, campaign.Id, "0xcc", false, 25, DateTime.UtcNow, "0x3"),
            ];

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 7, It.IsAny<CancellationToken>())).ReturnsAsync(proposal);
            _uow.Setup(x => x.Proposals.ListVotesByProposalAsync(proposal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(votes);

            var result = await _sut.Handle(new GetProposalVotersQuery(CampaignBuilder.Clone, 7), CancellationToken.None);

            result.ForWeight.Should().Be("70");
            result.AgainstWeight.Should().Be("25");
            result.ForCount.Should().Be(2);
            result.AgainstCount.Should().Be(1);
            result.Votes.Should().HaveCount(3);
        }

        [Fact]
        public async Task Handle_ProposalNotFound_Throws()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, 99, It.IsAny<CancellationToken>())).ReturnsAsync((Proposal?)null);

            var act = () => _sut.Handle(new GetProposalVotersQuery(CampaignBuilder.Clone, 99), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
