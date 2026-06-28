using Application.Features.Campaigns.Queries.GetCampaignDonations;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetCampaignDonations
{
    public class GetCampaignDonationsQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetCampaignDonationsQueryHandler _sut;

        public GetCampaignDonationsQueryHandlerTests() => _sut = new GetCampaignDonationsQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_ReturnsPagedDonations()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var donation = Donation.Index(campaign.Id, CampaignBuilder.Clone, CampaignBuilder.Donor, 500, DateTime.UtcNow, "0xtx", 1, 0);
            _uow.Setup(x => x.Donations.ListByCampaignAsync(campaign.Id, 1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<Donation>)[donation], 1));

            var result = await _sut.Handle(new GetCampaignDonationsQuery(CampaignBuilder.Clone, 1, 20), CancellationToken.None);

            result.Total.Should().Be(1);
            result.Items.Should().ContainSingle().Which.Amount.Should().Be("500");
        }

        [Fact]
        public async Task Handle_CampaignNotFound_Throws()
        {
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campaign?)null);

            var act = () => _sut.Handle(new GetCampaignDonationsQuery(CampaignBuilder.Clone, 1, 20), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
