using Application.Features.Campaigns.Commands.FileReport;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.FileReport
{
    public class FileReportCommandHandlerTests
    {
        // DefaultValue.Mock so Moderation.AddReportAsync resolves to an auto-created child repo.
        private readonly Mock<IUnitOfWork> _uow = new() { DefaultValue = DefaultValue.Mock };
        private readonly FileReportCommandHandler _sut;

        public FileReportCommandHandlerTests() => _sut = new FileReportCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_Valid_AddsReportAndFlagsCampaign()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var result = await _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "fraud"), CancellationToken.None);

            result.Reason.Should().Be("fraud");
            result.CampaignAddress.Should().Be(campaign.OnChainAddress);
            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.REPORTED);
            _uow.Verify(x => x.Moderation.AddReportAsync(It.IsAny<Report>()), Times.Once);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_ReportsMeetFloorAndRate_AutoSuspends()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            // 2 prior + this filing = 3 reporters; with 20 donors: 3 ≥ floor(3) and 3 ≥ 10%(=2) → suspend.
            _uow.Setup(x => x.Moderation.CountActiveReportersByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);
            _uow.Setup(x => x.Donations.CountDistinctDonorsByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(20);

            await _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "fraud"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.SUSPENDED);
            campaign.AppealDeadline.Should().BeNull(); // suspended ⇒ appealable anytime
        }

        [Fact]
        public async Task Handle_BelowFloor_StaysReported()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            // 1 prior + this filing = 2 reporters — under the floor of 3 → manual review, stays REPORTED.
            _uow.Setup(x => x.Moderation.CountActiveReportersByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1);
            _uow.Setup(x => x.Donations.CountDistinctDonorsByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(3);

            await _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "fraud"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.REPORTED);
        }

        [Fact]
        public async Task Handle_MeetsFloorButBelowRateAndCap_StaysReported()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            // 3 reporters against 100 donors: ≥ floor but 3 < 10%(=10) and 3 < cap(25) → stays REPORTED.
            _uow.Setup(x => x.Moderation.CountActiveReportersByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);
            _uow.Setup(x => x.Donations.CountDistinctDonorsByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(100);

            await _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "fraud"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.REPORTED);
        }

        [Fact]
        public async Task Handle_AbsoluteCapReached_AutoSuspends()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            // 25 reporters on a 1000-donor mega-campaign: below 10%(=100) but hits the absolute cap → suspend.
            _uow.Setup(x => x.Moderation.CountActiveReportersByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(24);
            _uow.Setup(x => x.Donations.CountDistinctDonorsByCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1000);

            await _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "fraud"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.SUSPENDED);
        }

        [Fact]
        public async Task Handle_ActiveReportExists_ThrowsBusinessRule()
        {
            // Reporter already has an unresolved (OPEN/REVIEWING) report on this campaign → blocked.
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Moderation.HasActiveReportByReporterAsync(campaign.Id, CampaignBuilder.Donor, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var act = () => _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "again"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.AlreadyExists);
            _uow.Verify(x => x.Moderation.AddReportAsync(It.IsAny<Report>()), Times.Never);
        }

        [Fact]
        public async Task Handle_CampaignNotFound_Throws()
        {
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campaign?)null);

            var act = () => _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "x"), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
