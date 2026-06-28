using System.Numerics;
using Application.Features.Users.Queries.GetUserAccount;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Users.Queries.GetUserAccount
{
    public class GetUserAccountQueryHandlerTests
    {
        private const string Addr = "0x1111111111111111111111111111111111111111";

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetUserAccountQueryHandler _sut;

        public GetUserAccountQueryHandlerTests() => _sut = new GetUserAccountQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_InvalidWallet_ThrowsBusinessRule()
        {
            var act = () => _sut.Handle(new GetUserAccountQuery("not-an-address"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == ErrorCodes.InvalidAddress);
        }

        [Fact]
        public async Task Handle_UnregisteredAddress_ReturnsStatsWithNullProfile()
        {
            _uow.Setup(x => x.Users.FindByNameAsync(Addr)).ReturnsAsync((User?)null);
            _uow.Setup(x => x.Donations.CountDistinctCampaignsByDonorAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(2);
            _uow.Setup(x => x.Donations.TotalDonatedByAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(new BigInteger(500));
            _uow.Setup(x => x.Campaigns.ListByCreatorAsync(Addr, 1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<Campaign>)[], 3));

            var result = await _sut.Handle(new GetUserAccountQuery(Addr), CancellationToken.None);

            result.IsRegistered.Should().BeFalse();
            result.FirstName.Should().BeNull();
            result.CampaignsDonatedCount.Should().Be(2);
            result.CampaignsCreatedCount.Should().Be(3);
            result.TotalDonated.Should().Be("500");
        }

        [Fact]
        public async Task Handle_RegisteredUser_IncludesProfile()
        {
            var user = User.RegisterWithWallet(WalletAddress.Create(Addr));
            user.UpdateProfile("Ada", "Lovelace", null, "math");
            _uow.Setup(x => x.Users.FindByNameAsync(Addr)).ReturnsAsync(user);
            _uow.Setup(x => x.Donations.CountDistinctCampaignsByDonorAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(0);
            _uow.Setup(x => x.Donations.TotalDonatedByAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(BigInteger.Zero);
            _uow.Setup(x => x.Campaigns.ListByCreatorAsync(Addr, 1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((IReadOnlyList<Campaign>)[], 0));

            var result = await _sut.Handle(new GetUserAccountQuery(Addr), CancellationToken.None);

            result.IsRegistered.Should().BeTrue();
            result.FirstName.Should().Be("Ada");
            result.Bio.Should().Be("math");
        }
    }
}
