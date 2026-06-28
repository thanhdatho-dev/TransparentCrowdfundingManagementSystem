using Application.Features.Admin.Commands.BanCampaign;
using Application.Features.Admin.Commands.BulkUpdateReportStatus;
using Application.Features.Admin.Commands.OpenAppeal;
using Application.Features.Admin.Commands.ResolveAppeal;
using Application.Features.Admin.Commands.SuspendCampaign;
using Application.Features.Admin.Commands.UnsuspendCampaign;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Admin.Commands
{
    public class AdminModerationCommandsTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();

        [Fact]
        public async Task OpenAppeal_SetsUnderAppealWithDeadline()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new OpenAppealCommandHandler(_uow.Object);

            await sut.Handle(new OpenAppealCommand(CampaignBuilder.Clone, "admin"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.UNDER_APPEAL);
            campaign.AppealDeadline.Should().NotBeNull();
        }

        [Fact]
        public async Task Suspend_SetsSuspended()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new SuspendCampaignCommandHandler(_uow.Object);

            await sut.Handle(new SuspendCampaignCommand(CampaignBuilder.Clone, "admin"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.SUSPENDED);
        }

        [Fact]
        public async Task Unsuspend_RestoresModeration()
        {
            var campaign = CampaignBuilder.Published();
            campaign.Suspend("admin");
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new UnsuspendCampaignCommandHandler(_uow.Object);

            await sut.Handle(new UnsuspendCampaignCommand(CampaignBuilder.Clone, "admin"), CancellationToken.None);

            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.NONE);
        }

        [Fact]
        public async Task Ban_OnChainCampaign_OwnerSignsAndMarks()
        {
            var campaign = CampaignBuilder.Published();
            var owner = new Mock<IOwnerTransactionService>();
            owner.Setup(x => x.BanCampaignAsync(It.IsAny<int>(), campaign.OnChainAddress!, It.IsAny<CancellationToken>())).ReturnsAsync("0xdeadbeef");
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new BanCampaignCommandHandler(_uow.Object, owner.Object);

            var result = await sut.Handle(new BanCampaignCommand(CampaignBuilder.Clone), CancellationToken.None);

            result.TxHash.Should().Be("0xdeadbeef");
            campaign.SuspensionRequestedAt.Should().NotBeNull();
            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.BANNED);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
            owner.Verify(x => x.BanCampaignAsync(It.IsAny<int>(), campaign.OnChainAddress!, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task BulkUpdateReportStatus_OpenTarget_Throws()
        {
            var sut = new BulkUpdateReportStatusCommandHandler(_uow.Object);

            var act = () => sut.Handle(new BulkUpdateReportStatusCommand(Guid.NewGuid(), ReportStatus.OPEN), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.ValidationError);
        }

        [Fact]
        public async Task BulkUpdateReportStatus_UpdatesEveryActiveReportAndReturnsCount()
        {
            var campaignId = Guid.NewGuid();
            var r1 = Report.Create(campaignId, CampaignBuilder.Donor, "spam", "T");
            var r2 = Report.Create(campaignId, CampaignBuilder.Creator, "scam", "T");
            _uow.Setup(x => x.Moderation.ListActiveReportsForUpdateByCampaignAsync(campaignId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<Report>)[r1, r2]);
            var sut = new BulkUpdateReportStatusCommandHandler(_uow.Object);

            var count = await sut.Handle(new BulkUpdateReportStatusCommand(campaignId, ReportStatus.RESOLVED), CancellationToken.None);

            count.Should().Be(2);
            r1.Status.Should().Be(ReportStatus.RESOLVED);
            r2.Status.Should().Be(ReportStatus.RESOLVED);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task BulkUpdateReportStatus_NoActiveReports_ReturnsZeroWithoutSaving()
        {
            var campaignId = Guid.NewGuid();
            _uow.Setup(x => x.Moderation.ListActiveReportsForUpdateByCampaignAsync(campaignId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<Report>)[]);
            var sut = new BulkUpdateReportStatusCommandHandler(_uow.Object);

            var count = await sut.Handle(new BulkUpdateReportStatusCommand(campaignId, ReportStatus.RESOLVED), CancellationToken.None);

            count.Should().Be(0);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task ResolveAppeal_Accept_RestoresCampaignAndMarksAccepted()
        {
            var campaign = CampaignBuilder.Published();
            campaign.OpenAppealWindow("admin", TimeSpan.FromHours(24)); // UNDER_APPEAL
            var appeal = Appeal.Create(campaign.Id, CampaignBuilder.Creator, "please", null, campaign.Title);
            _uow.Setup(x => x.Moderation.GetAppealForUpdateAsync(appeal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(appeal);
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new ResolveAppealCommandHandler(_uow.Object);

            await sut.Handle(new ResolveAppealCommand(appeal.Id, true, "admin"), CancellationToken.None);

            appeal.Status.Should().Be(AppealStatus.ACCEPTED);
            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.NONE);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task ResolveAppeal_Reject_KeepsCampaignUnderAppeal()
        {
            var campaign = CampaignBuilder.Published();
            campaign.OpenAppealWindow("admin", TimeSpan.FromHours(24));
            var appeal = Appeal.Create(campaign.Id, CampaignBuilder.Creator, "please", null, campaign.Title);
            _uow.Setup(x => x.Moderation.GetAppealForUpdateAsync(appeal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(appeal);
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new ResolveAppealCommandHandler(_uow.Object);

            await sut.Handle(new ResolveAppealCommand(appeal.Id, false, "admin"), CancellationToken.None);

            appeal.Status.Should().Be(AppealStatus.REJECTED);
            campaign.ModerationStatus.Should().Be(CampaignModerationStatus.UNDER_APPEAL);
        }

        [Fact]
        public async Task ResolveAppeal_AlreadyResolved_Throws()
        {
            var campaign = CampaignBuilder.Published();
            campaign.OpenAppealWindow("admin", TimeSpan.FromHours(24));
            var appeal = Appeal.Create(campaign.Id, CampaignBuilder.Creator, "please", null, campaign.Title);
            appeal.Resolve(AppealStatus.ACCEPTED, campaign.Title); // already terminal
            _uow.Setup(x => x.Moderation.GetAppealForUpdateAsync(appeal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(appeal);
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new ResolveAppealCommandHandler(_uow.Object);

            var act = () => sut.Handle(new ResolveAppealCommand(appeal.Id, false, "admin"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
        }

        [Fact]
        public async Task Ban_NotOnChain_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Verified(); // no OnChainAddress
            var owner = new Mock<IOwnerTransactionService>();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            var sut = new BanCampaignCommandHandler(_uow.Object, owner.Object);

            var act = () => sut.Handle(new BanCampaignCommand("0xnope"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
            owner.Verify(x => x.BanCampaignAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
