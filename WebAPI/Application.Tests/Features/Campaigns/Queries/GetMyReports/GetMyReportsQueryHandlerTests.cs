using Application.Features.Campaigns.Queries.GetMyReports;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetMyReports
{
    public class GetMyReportsQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetMyReportsQueryHandler _sut;

        public GetMyReportsQueryHandlerTests() => _sut = new GetMyReportsQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_ReturnsReportsWithCampaignAddress()
        {
            var campaign = CampaignBuilder.Published();
            var report = Report.Create(campaign.Id, CampaignBuilder.Donor, "reason", campaign.Title);
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Moderation.ListReportsByCampaignAndReporterAsync(campaign.Id, CampaignBuilder.Donor, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<Report>)[report]);

            var result = await _sut.Handle(new GetMyReportsQuery(CampaignBuilder.Clone, CampaignBuilder.Donor), CancellationToken.None);

            result.Should().ContainSingle();
            result[0].CampaignAddress.Should().Be(campaign.OnChainAddress);
        }
    }
}
