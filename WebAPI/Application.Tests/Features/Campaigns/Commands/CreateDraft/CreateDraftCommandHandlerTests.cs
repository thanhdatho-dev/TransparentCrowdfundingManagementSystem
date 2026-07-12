using System.Numerics;
using Application.Features.Campaigns.Commands.CreateDraft;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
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
        private readonly Mock<IChainQueryService> _chain = new();
        private readonly CreateDraftCommandHandler _sut;

        public CreateDraftCommandHandlerTests()
        {
            // Default: creator holds plenty of USDT to cover the 5% deposit.
            _chain.Setup(x => x.GetUsdtBalanceAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(CampaignBuilder.Target); // == target, so >= 5% fee
            _sut = new CreateDraftCommandHandler(_uow.Object, _chain.Object);
        }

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

        [Fact]
        public async Task Handle_BalanceBelowDeposit_ThrowsBusinessRule()
        {
            // Balance is under 5% of the target → cannot back the deposit. Blocks a UI-bypass draft.
            var fee = CampaignBuilder.Target * 5 / 100;
            _chain.Setup(x => x.GetUsdtBalanceAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(fee - BigInteger.One);
            var cmd = new CreateDraftCommand(
                CampaignBuilder.Creator, "T", "D", "medical",
                CampaignBuilder.Target.ToString(), DateTime.UtcNow.AddDays(30), [],
                OnChainConstants.SepoliaChainId);

            var act = () => _sut.Handle(cmd, CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InsufficientBalance);
            _uow.Verify(x => x.Campaigns.AddAsync(It.IsAny<Campaign>()), Times.Never);
        }
    }
}
