using Application.Exceptions;
using Application.Features.Campaigns.Commands.SubmitAppeal;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.SubmitAppeal
{
    public class SubmitAppealCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly SubmitAppealCommandHandler _sut;

        public SubmitAppealCommandHandlerTests() => _sut = new SubmitAppealCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_Owner_NoExistingAppeal_AddsAppeal()
        {
            var campaign = CampaignBuilder.Published();
            campaign.OpenAppealWindow("admin", TimeSpan.FromHours(24));
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Moderation.AppealExistsForCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await _sut.Handle(new SubmitAppealCommand(CampaignBuilder.Clone, CampaignBuilder.Creator, "please"), CancellationToken.None);

            result.Content.Should().Be("please");
            result.AppealDeadline.Should().NotBeNull();
            _uow.Verify(x => x.Moderation.AddAppealAsync(It.IsAny<Appeal>()), Times.Once);
        }

        [Fact]
        public async Task Handle_Suspended_AddsAppeal()
        {
            // A directly-suspended campaign (no appeal window was ever opened) is still contestable.
            var campaign = CampaignBuilder.Published();
            campaign.Suspend("admin");
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Moderation.AppealExistsForCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await _sut.Handle(new SubmitAppealCommand(CampaignBuilder.Clone, CampaignBuilder.Creator, "please unhide"), CancellationToken.None);

            result.Content.Should().Be("please unhide");
            _uow.Verify(x => x.Moderation.AddAppealAsync(It.IsAny<Appeal>()), Times.Once);
        }

        [Fact]
        public async Task Handle_DuplicateAppeal_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published();
            campaign.OpenAppealWindow("admin", TimeSpan.FromHours(24));
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _uow.Setup(x => x.Moderation.AppealExistsForCampaignAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var act = () => _sut.Handle(new SubmitAppealCommand(CampaignBuilder.Clone, CampaignBuilder.Creator, "again"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.AlreadyExists);
        }

        [Fact]
        public async Task Handle_NotUnderAppeal_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Published(); // ModerationStatus = NONE (no appeal window open)
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(new SubmitAppealCommand(CampaignBuilder.Clone, CampaignBuilder.Creator, "x"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(new SubmitAppealCommand(CampaignBuilder.Clone, "0x9999999999999999999999999999999999999999", "x"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
