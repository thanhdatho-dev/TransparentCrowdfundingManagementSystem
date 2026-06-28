using Application.Features.Campaigns.Queries.GetCampaignById;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetCampaignById
{
    public class GetCampaignByIdQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetCampaignByIdQueryHandler _sut;

        public GetCampaignByIdQueryHandlerTests() => _sut = new GetCampaignByIdQueryHandler(_uow.Object);

        private void Setup(Campaign c) =>
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(c.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(c);

        [Fact]
        public async Task Handle_PublishedCampaign_VisibleToAnonymous()
        {
            var c = CampaignBuilder.Published();
            Setup(c);

            var result = await _sut.Handle(new GetCampaignByIdQuery(c.Id, RequestorWallet: null, IsAdmin: false), CancellationToken.None);

            result.Id.Should().Be(c.Id);
            result.Status.Should().Be("FUNDING"); // PUBLISHED → effective chain state
        }

        [Fact]
        public async Task Handle_DraftCampaign_VisibleToOwner_WithPublishableMappingWhenVerified()
        {
            var c = CampaignBuilder.Verified();
            Setup(c);

            var result = await _sut.Handle(
                new GetCampaignByIdQuery(c.Id, RequestorWallet: CampaignBuilder.Creator, IsAdmin: false), CancellationToken.None);

            result.Id.Should().Be(c.Id);
            result.Status.Should().Be("PUBLISHABLE"); // VERIFIED surfaces as PUBLISHABLE to clients
        }

        [Fact]
        public async Task Handle_DraftCampaign_VisibleToAdmin()
        {
            var c = CampaignBuilder.Draft();
            Setup(c);

            var result = await _sut.Handle(
                new GetCampaignByIdQuery(c.Id, RequestorWallet: "0x9999999999999999999999999999999999999999", IsAdmin: true), CancellationToken.None);

            result.Status.Should().Be("DRAFT");
        }

        [Fact]
        public async Task Handle_UnpublishedCampaign_HiddenFromOtherUsers_ThrowsNotFound()
        {
            var c = CampaignBuilder.Draft();
            Setup(c);

            var act = () => _sut.Handle(
                new GetCampaignByIdQuery(c.Id, RequestorWallet: CampaignBuilder.Donor, IsAdmin: false), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }

        [Fact]
        public async Task Handle_MissingCampaign_ThrowsNotFound()
        {
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Campaign?)null);

            var act = () => _sut.Handle(
                new GetCampaignByIdQuery(Guid.NewGuid(), RequestorWallet: CampaignBuilder.Creator, IsAdmin: true), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
