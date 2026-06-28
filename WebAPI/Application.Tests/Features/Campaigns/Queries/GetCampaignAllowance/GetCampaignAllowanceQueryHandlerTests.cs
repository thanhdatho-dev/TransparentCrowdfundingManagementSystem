using System.Numerics;
using Application.Features.Campaigns.Queries.GetCampaignAllowance;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetCampaignAllowance
{
    public class GetCampaignAllowanceQueryHandlerTests
    {
        private static readonly string Campaign = CampaignBuilder.Clone;
        private const string Donor = "0x3333333333333333333333333333333333333333";

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<IChainQueryService> _chain = new();
        private readonly GetCampaignAllowanceQueryHandler _sut;

        public GetCampaignAllowanceQueryHandlerTests()
        {
            _uow.Setup(x => x.Campaigns.GetByAddressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(CampaignBuilder.Published());
            _sut = new GetCampaignAllowanceQueryHandler(_uow.Object, _chain.Object);
        }

        [Fact]
        public async Task Handle_WithAmount_NeedsApprovalWhenAllowanceShort()
        {
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), Donor, Campaign, It.IsAny<CancellationToken>())).ReturnsAsync(new BigInteger(100));

            var result = await _sut.Handle(new GetCampaignAllowanceQuery(Campaign, Donor, "500"), CancellationToken.None);

            result.Required.Should().Be("500");
            result.Current.Should().Be("100");
            result.NeedsApproval.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithAmount_SufficientAllowance_NoApproval()
        {
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), Donor, Campaign, It.IsAny<CancellationToken>())).ReturnsAsync(new BigInteger(1000));

            var result = await _sut.Handle(new GetCampaignAllowanceQuery(Campaign, Donor, "500"), CancellationToken.None);

            result.NeedsApproval.Should().BeFalse();
        }

        [Fact]
        public async Task Handle_NoAmount_NeedsApprovalOnlyWhenZero()
        {
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), Donor, Campaign, It.IsAny<CancellationToken>())).ReturnsAsync(BigInteger.Zero);

            var result = await _sut.Handle(new GetCampaignAllowanceQuery(Campaign, Donor, null), CancellationToken.None);

            result.Required.Should().Be("0");
            result.NeedsApproval.Should().BeTrue();
        }
    }
}
