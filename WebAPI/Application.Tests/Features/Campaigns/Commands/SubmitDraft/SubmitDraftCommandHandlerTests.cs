using Application.Exceptions;
using Application.Features.Campaigns.Commands.SubmitDraft;
using Application.Tests.TestHelpers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.SubmitDraft
{
    public class SubmitDraftCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly SubmitDraftCommandHandler _sut;

        public SubmitDraftCommandHandlerTests() => _sut = new SubmitDraftCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_Owner_TransitionsToPending()
        {
            var campaign = CampaignBuilder.Draft();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            await _sut.Handle(new SubmitDraftCommand(campaign.Id, CampaignBuilder.Creator), CancellationToken.None);

            campaign.Web2Status.Should().Be(CampaignWeb2Status.PENDING);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Draft();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(campaign);

            var act = () => _sut.Handle(new SubmitDraftCommand(campaign.Id, "0x9999999999999999999999999999999999999999"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
