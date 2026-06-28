using Application.Features.Admin.Commands.ApproveCampaign;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Admin.Commands.ApproveCampaign
{
    public class ApproveCampaignCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly ApproveCampaignCommandHandler _sut;

        public ApproveCampaignCommandHandlerTests() => _sut = new ApproveCampaignCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_PendingCampaign_BecomesVerified()
        {
            var campaign = CampaignBuilder.Draft();
            campaign.Submit(); // → PENDING
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            await _sut.Handle(new ApproveCampaignCommand(campaign.Id, "admin-1"), CancellationToken.None);

            campaign.Web2Status.Should().Be(CampaignWeb2Status.VERIFIED);
            campaign.ReviewedBy.Should().Be("admin-1");
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_NotFound_Throws()
        {
            _uow.Setup(x => x.Campaigns.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campaign?)null);

            var act = () => _sut.Handle(new ApproveCampaignCommand(Guid.NewGuid(), "admin"), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
