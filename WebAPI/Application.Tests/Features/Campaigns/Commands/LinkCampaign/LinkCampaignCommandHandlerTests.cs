using Application.Exceptions;
using Application.Features.Campaigns.Commands.LinkCampaign;
using Application.Interfaces.Services;
using Application.Tests.TestHelpers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.LinkCampaign
{
    public class LinkCampaignCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ITempMediaStorage> _temp = new();
        private readonly Mock<IMediaStorage> _permanent = new();
        private readonly LinkCampaignCommandHandler _sut;

        public LinkCampaignCommandHandlerTests() =>
            _sut = new LinkCampaignCommandHandler(
                _uow.Object, _temp.Object, _permanent.Object,
                Mock.Of<ILogger<LinkCampaignCommandHandler>>());

        [Fact]
        public async Task Handle_VerifiedOwned_PublishesAndLinks()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            await _sut.Handle(new LinkCampaignCommand(campaign.Id, 11155111, CampaignBuilder.Clone, CampaignBuilder.Creator), CancellationToken.None);

            campaign.Web2Status.Should().Be(CampaignWeb2Status.PUBLISHED);
            campaign.OnChainAddress.Should().Be(CampaignBuilder.Clone.ToLowerInvariant());
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            var act = () => _sut.Handle(new LinkCampaignCommand(campaign.Id, 11155111, CampaignBuilder.Clone, "0x9999999999999999999999999999999999999999"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
