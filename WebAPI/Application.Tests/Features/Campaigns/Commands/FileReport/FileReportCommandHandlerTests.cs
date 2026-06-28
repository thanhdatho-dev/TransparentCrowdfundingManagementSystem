using Application.Features.Campaigns.Commands.FileReport;
using Application.Tests.TestHelpers;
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
        public async Task Handle_CampaignNotFound_Throws()
        {
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campaign?)null);

            var act = () => _sut.Handle(new FileReportCommand(CampaignBuilder.Clone, CampaignBuilder.Donor, "x"), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
