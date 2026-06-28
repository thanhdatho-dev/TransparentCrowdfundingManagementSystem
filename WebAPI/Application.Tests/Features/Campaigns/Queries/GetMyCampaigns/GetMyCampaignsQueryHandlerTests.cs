using Application.Features.Campaigns.Queries.GetMyCampaigns;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetMyCampaigns
{
    public class GetMyCampaignsQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetMyCampaignsQueryHandler _sut;

        public GetMyCampaignsQueryHandlerTests() => _sut = new GetMyCampaignsQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_ReturnsPagedSummaries()
        {
            IReadOnlyList<Campaign> items = [CampaignBuilder.Draft(), CampaignBuilder.Verified()];
            _uow.Setup(x => x.Campaigns.ListByCreatorAsync(CampaignBuilder.Creator, 1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync((items, 2));

            var result = await _sut.Handle(new GetMyCampaignsQuery(CampaignBuilder.Creator, 1, 20), CancellationToken.None);

            result.Items.Should().HaveCount(2);
            result.Total.Should().Be(2);
            result.Page.Should().Be(1);
        }

        [Fact]
        public async Task Handle_ClampsInvalidPaging()
        {
            _uow.Setup(x => x.Campaigns.ListByCreatorAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<Campaign>)[], 0));

            var result = await _sut.Handle(new GetMyCampaignsQuery(CampaignBuilder.Creator, 0, 9999), CancellationToken.None);

            result.Page.Should().Be(1);
            result.PageSize.Should().Be(20);
        }
    }
}
