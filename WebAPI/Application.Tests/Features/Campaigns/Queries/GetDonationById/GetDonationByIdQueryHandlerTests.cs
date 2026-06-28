using Application.Features.Campaigns.Queries.GetDonationById;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetDonationById
{
    public class GetDonationByIdQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetDonationByIdQueryHandler _sut;

        public GetDonationByIdQueryHandlerTests() => _sut = new GetDonationByIdQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_DonationBelongsToCampaign_ReturnsDto()
        {
            var campaign = CampaignBuilder.Published();
            var donation = Donation.Index(campaign.Id, CampaignBuilder.Clone, CampaignBuilder.Donor, 42, DateTime.UtcNow, "0xtx", 1, 0);
            donation.Id = Guid.NewGuid();

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Donations.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>())).ReturnsAsync(donation);

            var result = await _sut.Handle(new GetDonationByIdQuery(CampaignBuilder.Clone, donation.Id), CancellationToken.None);

            result.Amount.Should().Be("42");
        }

        [Fact]
        public async Task Handle_DonationFromAnotherCampaign_Throws()
        {
            var campaign = CampaignBuilder.Published();
            var foreign = Donation.Index(Guid.NewGuid(), "0xother", CampaignBuilder.Donor, 1, DateTime.UtcNow, "0xtx", 1, 0);
            foreign.Id = Guid.NewGuid();

            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Donations.GetByIdAsync(foreign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(foreign);

            var act = () => _sut.Handle(new GetDonationByIdQuery(CampaignBuilder.Clone, foreign.Id), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
