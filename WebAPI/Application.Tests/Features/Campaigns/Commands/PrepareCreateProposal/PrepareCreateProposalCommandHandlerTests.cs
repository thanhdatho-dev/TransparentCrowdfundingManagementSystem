using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Features.Campaigns.Commands.PrepareCreateProposal;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<ITransactionBuilder> _tx = new();
        private readonly PrepareCreateProposalCommandHandler _sut;

        public PrepareCreateProposalCommandHandlerTests()
        {
            _tx.Setup(x => x.BuildCreateProposal(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<byte[]>>(), It.IsAny<BigInteger>(), It.IsAny<BigInteger>()))
                .Returns(new PreparedTransactionDto());
            _sut = new PrepareCreateProposalCommandHandler(_uow.Object, _tx.Object);
        }

        private static PrepareCreateProposalCommand Cmd(string amount, string? creator = null) =>
            new(CampaignBuilder.Clone, creator ?? CampaignBuilder.Creator, ["cid1"], amount, DateTime.UtcNow.AddDays(2));

        [Fact]
        public async Task Handle_AmountWithinBounds_BuildsProposal()
        {
            var campaign = CampaignBuilder.Published(); // target = 1000 USDT → 5%..20% = 50..200 USDT
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (100 * OnChainConstants.OneUsdt).ToString(); // 10% — within bounds
            var result = await _sut.Handle(Cmd(amount), CancellationToken.None);

            result.Should().NotBeNull();
            _tx.Verify(x => x.BuildCreateProposal(campaign.ChainId, campaign.OnChainAddress!, It.IsAny<IReadOnlyList<byte[]>>(),
                100 * OnChainConstants.OneUsdt, It.IsAny<BigInteger>()), Times.Once);
        }

        [Fact]
        public async Task Handle_AmountBelowFivePercent_ThrowsInvalidAmount()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (10 * OnChainConstants.OneUsdt).ToString(); // 1% — too small
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_AmountAboveTwentyPercent_ThrowsInvalidAmount()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var amount = (300 * OnChainConstants.OneUsdt).ToString(); // 30% — too large
            var act = () => _sut.Handle(Cmd(amount), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAmount);
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Published();
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(CampaignBuilder.Clone, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(Cmd((100 * OnChainConstants.OneUsdt).ToString(), "0x9999999999999999999999999999999999999999"), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
