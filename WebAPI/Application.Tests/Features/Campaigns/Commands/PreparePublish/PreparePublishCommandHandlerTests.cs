using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Features.Campaigns.Commands.PreparePublish;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.PreparePublish
{
    public class PreparePublishCommandHandlerTests
    {
        private const string Platform = "0x4444444444444444444444444444444444444444";

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<IChainQueryService> _chain = new();
        private readonly Mock<ITransactionBuilder> _tx = new();
        private readonly PreparePublishCommandHandler _sut;

        public PreparePublishCommandHandlerTests()
        {
            _tx.Setup(x => x.PlatformAddress(It.IsAny<int>())).Returns(Platform);
            _tx.Setup(x => x.BuildApprove(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<BigInteger>())).Returns(new PreparedTransactionDto());
            _tx.Setup(x => x.BuildPublish(It.IsAny<int>(), It.IsAny<BigInteger>(), It.IsAny<BigInteger>(), It.IsAny<byte>())).Returns(new PreparedTransactionDto());
            // Default: creator can cover the 5% deposit fee.
            _chain.Setup(x => x.GetUsdtBalanceAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(CampaignBuilder.Target);
            _sut = new PreparePublishCommandHandler(_uow.Object, _chain.Object, _tx.Object);
        }

        [Fact]
        public async Task Handle_AllowanceShort_IncludesApprove()
        {
            var campaign = CampaignBuilder.Verified(); // VERIFIED, EndAt set
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), CampaignBuilder.Creator, Platform, It.IsAny<CancellationToken>()))
                .ReturnsAsync(BigInteger.Zero);

            var result = await _sut.Handle(new PreparePublishCommand(campaign.Id, CampaignBuilder.Creator, 11155111), CancellationToken.None);

            result.NeedsApproval.Should().BeTrue();
            result.Approve.Should().NotBeNull();
            result.Transaction.Should().NotBeNull();
            // fee = target * 5%
            _tx.Verify(x => x.BuildApprove(11155111, Platform, CampaignBuilder.Target * 5 / 100), Times.Once);
        }

        [Fact]
        public async Task Handle_AllowanceSufficient_OmitsApprove()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), CampaignBuilder.Creator, Platform, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CampaignBuilder.Target); // way more than the 5% fee

            var result = await _sut.Handle(new PreparePublishCommand(campaign.Id, CampaignBuilder.Creator, 11155111), CancellationToken.None);

            result.NeedsApproval.Should().BeFalse();
            result.Approve.Should().BeNull();
        }

        [Fact]
        public async Task Handle_InsufficientBalance_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _chain.Setup(x => x.GetUsdtBalanceAsync(It.IsAny<int>(), CampaignBuilder.Creator, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CampaignBuilder.Target * 5 / 100 - BigInteger.One); // one wei short of the fee

            var act = () => _sut.Handle(new PreparePublishCommand(campaign.Id, CampaignBuilder.Creator, 11155111), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InsufficientBalance);
        }

        [Fact]
        public async Task Handle_NotVerified_ThrowsBusinessRule()
        {
            var campaign = CampaignBuilder.Draft(); // still DRAFT
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(new PreparePublishCommand(campaign.Id, CampaignBuilder.Creator, 11155111), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(new PreparePublishCommand(campaign.Id, "0x9999999999999999999999999999999999999999", 11155111), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
