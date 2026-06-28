using System.Numerics;
using Application.Exceptions;
using Application.Features.Campaigns.Queries.GetPublishAllowance;
using Application.Interfaces.Blockchain;
using Application.Tests.TestHelpers;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetPublishAllowance
{
    public class GetPublishAllowanceQueryHandlerTests
    {
        private const string Platform = "0x4444444444444444444444444444444444444444";

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly Mock<IChainQueryService> _chain = new();
        private readonly Mock<ITransactionBuilder> _tx = new();
        private readonly GetPublishAllowanceQueryHandler _sut;

        public GetPublishAllowanceQueryHandlerTests()
        {
            _tx.Setup(x => x.PlatformAddress(It.IsAny<int>())).Returns(Platform);
            _sut = new GetPublishAllowanceQueryHandler(_uow.Object, _chain.Object, _tx.Object);
        }

        [Fact]
        public async Task Handle_ReturnsFeeAndNeedsApprovalFlag()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
            _chain.Setup(x => x.GetAllowanceAsync(It.IsAny<int>(), CampaignBuilder.Creator, Platform, It.IsAny<CancellationToken>()))
                .ReturnsAsync(BigInteger.Zero);

            var result = await _sut.Handle(new GetPublishAllowanceQuery(campaign.Id, CampaignBuilder.Creator, 11155111), CancellationToken.None);

            result.Required.Should().Be((CampaignBuilder.Target * 5 / 100).ToString());
            result.Current.Should().Be("0");
            result.NeedsApproval.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_NotOwner_ThrowsForbidden()
        {
            var campaign = CampaignBuilder.Verified();
            _uow.Setup(x => x.Campaigns.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);

            var act = () => _sut.Handle(new GetPublishAllowanceQuery(campaign.Id, "0x9999999999999999999999999999999999999999", 11155111), CancellationToken.None);

            await act.Should().ThrowAsync<ForbiddenException>();
        }
    }
}
