using System.Numerics;
using Application.Features.Users.Commands.UpdateProfile;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Users.Commands.UpdateProfile
{
    public class UpdateProfileCommandHandlerTests
    {
        private const string Addr = "0x1111111111111111111111111111111111111111";

        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly UpdateProfileCommandHandler _sut;

        public UpdateProfileCommandHandlerTests() => _sut = new UpdateProfileCommandHandler(_uow.Object);

        [Fact]
        public async Task Handle_ExistingUser_UpdatesAndReturnsDto()
        {
            var user = User.RegisterWithWallet(WalletAddress.Create(Addr));
            _uow.Setup(x => x.Users.FindByNameAsync(Addr)).ReturnsAsync(user);
            _uow.Setup(x => x.Users.UpdateAsync(user)).ReturnsAsync(true);
            _uow.Setup(x => x.Donations.CountDistinctCampaignsByDonorAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(0);
            _uow.Setup(x => x.Donations.TotalDonatedByAsync(Addr, It.IsAny<CancellationToken>())).ReturnsAsync(BigInteger.Zero);
            _uow.Setup(x => x.Campaigns.ListByCreatorAsync(Addr, 1, 1, It.IsAny<CancellationToken>())).ReturnsAsync(((IReadOnlyList<Campaign>)[], 0));

            var result = await _sut.Handle(new UpdateProfileCommand(Addr, "Grace", "Hopper", null, null), CancellationToken.None);

            result.FirstName.Should().Be("Grace");
            result.LastName.Should().Be("Hopper");
            _uow.Verify(x => x.Users.UpdateAsync(user), Times.Once);
        }

        [Fact]
        public async Task Handle_UserNotFound_Throws()
        {
            _uow.Setup(x => x.Users.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

            var act = () => _sut.Handle(new UpdateProfileCommand(Addr, "X", null, null, null), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }

        [Fact]
        public async Task Handle_UpdateFails_ThrowsBusinessRule()
        {
            var user = User.RegisterWithWallet(WalletAddress.Create(Addr));
            _uow.Setup(x => x.Users.FindByNameAsync(Addr)).ReturnsAsync(user);
            _uow.Setup(x => x.Users.UpdateAsync(user)).ReturnsAsync(false);

            var act = () => _sut.Handle(new UpdateProfileCommand(Addr, "X", null, null, null), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
        }
    }
}
