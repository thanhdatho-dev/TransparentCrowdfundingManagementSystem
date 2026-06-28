using Application.Features.Admin.Queries.GetAppeals;
using Application.Features.Admin.Queries.GetCampaignForReview;
using Application.Features.Admin.Queries.GetPendingCampaigns;
using Application.Features.Admin.Queries.GetReportById;
using Application.Features.Admin.Queries.GetReportedCampaigns;
using Application.Features.Admin.Queries.GetReports;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ReadModels;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Admin.Queries
{
    public class AdminQueriesTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();

        [Fact]
        public async Task GetPendingCampaigns_ReturnsPagedSummaries()
        {
            IReadOnlyList<Campaign> items = [CampaignBuilder.Draft()];
            // No status → handler defaults to PENDING (awaiting-review queue).
            _uow.Setup(x => x.Campaigns.ListForReviewAsync(CampaignWeb2Status.PENDING, 1, 20, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((items, 1));
            var sut = new GetPendingCampaignsQueryHandler(_uow.Object);

            var result = await sut.Handle(new GetPendingCampaignsQuery(1, 20), CancellationToken.None);

            result.Total.Should().Be(1);
            result.Items.Should().ContainSingle();
        }

        [Fact]
        public async Task GetCampaignForReview_NotFound_Throws()
        {
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campaign?)null);
            var sut = new GetCampaignForReviewQueryHandler(_uow.Object);

            var act = () => sut.Handle(new GetCampaignForReviewQuery(Guid.NewGuid()), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }

        [Fact]
        public async Task GetReports_ParsesStatusFilter()
        {
            ReportStatus? captured = null;
            _uow.Setup(x => x.Moderation.ListReportsAsync(It.IsAny<ReportStatus?>(), It.IsAny<Guid?>(), 1, 20, It.IsAny<CancellationToken>()))
                .Callback<ReportStatus?, Guid?, int, int, CancellationToken>((s, _, _, _, _) => captured = s)
                .ReturnsAsync(((IReadOnlyList<Report>)[], 0));
            var sut = new GetReportsQueryHandler(_uow.Object);

            await sut.Handle(new GetReportsQuery("OPEN", 1, 20), CancellationToken.None);

            captured.Should().Be(ReportStatus.OPEN);
        }

        [Fact]
        public async Task GetReports_UnknownStatus_PassesNull()
        {
            ReportStatus? captured = ReportStatus.OPEN;
            _uow.Setup(x => x.Moderation.ListReportsAsync(It.IsAny<ReportStatus?>(), It.IsAny<Guid?>(), 1, 20, It.IsAny<CancellationToken>()))
                .Callback<ReportStatus?, Guid?, int, int, CancellationToken>((s, _, _, _, _) => captured = s)
                .ReturnsAsync(((IReadOnlyList<Report>)[], 0));
            var sut = new GetReportsQueryHandler(_uow.Object);

            await sut.Handle(new GetReportsQuery("garbage", 1, 20), CancellationToken.None);

            captured.Should().BeNull();
        }

        [Fact]
        public async Task GetReportedCampaigns_ReturnsPagedAggregates()
        {
            var summary = new ReportedCampaignSummary
            {
                CampaignId = Guid.NewGuid(),
                CampaignTitle = "T",
                TotalReports = 5,
                OpenCount = 3,
                DistinctReporters = 4,
                LatestReportAt = DateTime.UtcNow
            };
            _uow.Setup(x => x.Moderation.ListReportedCampaignsAsync(It.IsAny<ReportStatus?>(), 1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<ReportedCampaignSummary>)[summary], 1));
            var sut = new GetReportedCampaignsQueryHandler(_uow.Object);

            var result = await sut.Handle(new GetReportedCampaignsQuery(null, 1, 20), CancellationToken.None);

            result.Total.Should().Be(1);
            result.Items.Should().ContainSingle();
            result.Items[0].OpenCount.Should().Be(3);
            result.Items[0].DistinctReporters.Should().Be(4);
        }

        [Fact]
        public async Task GetReportById_NotFound_Throws()
        {
            _uow.Setup(x => x.Moderation.GetReportByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Report?)null);
            var sut = new GetReportByIdQueryHandler(_uow.Object);

            var act = () => sut.Handle(new GetReportByIdQuery(Guid.NewGuid()), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }

        [Fact]
        public async Task GetAppeals_ReturnsPaged()
        {
            var appeal = Appeal.Create(Guid.NewGuid(), CampaignBuilder.Creator, "c", null, "Title");
            _uow.Setup(x => x.Moderation.ListAppealsAsync(It.IsAny<AppealStatus?>(), 1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<Appeal>)[appeal], 1));
            var sut = new GetAppealsQueryHandler(_uow.Object);

            var result = await sut.Handle(new GetAppealsQuery(1, 20), CancellationToken.None);

            result.Total.Should().Be(1);
        }
    }
}
