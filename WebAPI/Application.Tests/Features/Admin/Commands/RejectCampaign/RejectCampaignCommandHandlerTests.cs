using Application.Features.Admin.Commands.RejectCampaign;
using Application.Tests.TestHelpers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Admin.Commands.RejectCampaign
{
    public class RejectCampaignCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly RejectCampaignCommandHandler _sut;

        public RejectCampaignCommandHandlerTests() => _sut = new RejectCampaignCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_PendingCampaign_BecomesRejectedWithReason()
        {
            var campaign = CampaignBuilder.Draft();
            campaign.Submit();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            await _sut.Handle(new RejectCampaignCommand(campaign.Id, "admin", "low quality"), CancellationToken.None);

            campaign.Web2Status.Should().Be(CampaignWeb2Status.REJECTED);
            campaign.RejectionReason.Should().Be("low quality");
        }
    }
}
