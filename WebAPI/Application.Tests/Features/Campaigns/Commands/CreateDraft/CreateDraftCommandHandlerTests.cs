using Application.Features.Campaigns.Commands.CreateDraft;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.CreateDraft
{
    public class CreateDraftCommandHandlerTests
    {
        // DefaultValue.Mock: the handler calls Campaigns.AddAsync without us stubbing it, so let
        // Moq auto-create the child repo + return a completed Task.
        private readonly Mock<IUnitOfWork> _uow = new() { DefaultValue = DefaultValue.Mock };
        private readonly CreateDraftCommandHandler _sut;

        public CreateDraftCommandHandlerTests() => _sut = new CreateDraftCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_ValidDraft_PersistsAndReturnsDetail()
        {
            var cmd = new CreateDraftCommand(
                CampaignBuilder.Creator, "My Title", "My Story", "medical",
                CampaignBuilder.Target.ToString(), DateTime.UtcNow.AddDays(30), ["a.png", "b.png"],
                Domain.Constants.OnChainConstants.SepoliaChainId);

            var result = await _sut.Handle(cmd, CancellationToken.None);

            result.Title.Should().Be("My Title");
            result.Category.Should().Be("medical");
            result.Web2Status.Should().Be("DRAFT");
            result.Images.Should().HaveCount(2);
            _uow.Verify(x => x.Campaigns.AddAsync(It.IsAny<Campaign>()), Times.Once);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_NoImages_DoesNotFail()
        {
            var cmd = new CreateDraftCommand(
                CampaignBuilder.Creator, "T", "D", "education",
                CampaignBuilder.Target.ToString(), DateTime.UtcNow.AddDays(10), [],
                Domain.Constants.OnChainConstants.SepoliaChainId);

            var result = await _sut.Handle(cmd, CancellationToken.None);

            result.Images.Should().BeEmpty();
        }
    }
}
