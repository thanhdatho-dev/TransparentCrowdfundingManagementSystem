using Application.Exceptions;
using Application.Features.Campaigns.Commands.UpdateDraft;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.UpdateDraft
{
    public class UpdateDraftCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly UpdateDraftCommandHandler _sut;

        public UpdateDraftCommandHandlerTests() => _sut = new UpdateDraftCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_Owner_AppliesChanges()
        {
            var campaign = CampaignBuilder.Draft();
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            var cmd = new UpdateDraftCommand(campaign.Id, CampaignBuilder.Creator, "Edited", null, null, null, null, null, null);
            var result = await _sut.Handle(cmd, CancellationToken.None);

            result.Title.Should().Be("Edited");
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Draft();
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            var cmd = new UpdateDraftCommand(campaign.Id, "0x9999999999999999999999999999999999999999", "X", null, null, null, null, null, null);
            var act = () => _sut.Handle(cmd, CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>().Where(e => e.ErrorCode == ErrorCodes.Forbidden);
        }

        [Fact]
        public async Task Handle_CampaignNotFound_ThrowsNotFound()
        {
            _uow.Setup(x => x.Campaigns.GetByIdWithImagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Domain.Entities.Campaign?)null);

            var cmd = new UpdateDraftCommand(Guid.NewGuid(), CampaignBuilder.Creator, "X", null, null, null, null, null, null);
            var act = () => _sut.Handle(cmd, CancellationToken.None);

            await act.Should().ThrowAsync<Domain.Exceptions.DomainExceptions.EntityNotFoundException>();
        }
    }
}
