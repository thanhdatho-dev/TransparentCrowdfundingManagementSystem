using Application.Exceptions;
using Application.Features.Auth.Commands.Refresh;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Auth.Commands.Refresh
{
    public class RefreshCommandHandlerTests
    {
        private readonly Mock<ICacheService> _cacheMock = new();
        private readonly Mock<ITokenService> _tokenServiceMock = new();
        private readonly Mock<IUnitOfWork> _uowMock = new();
        private readonly RefreshCommandHandler _sut;

        private const string TokenJti = "jti-123";
        private const string UserId = "user-id-123";
        private const string UsedRefreshToken = "old-refresh-token";
        private const string UsedAccessToken = "old-access-token";

        public RefreshCommandHandlerTests()
        {
            _sut = new RefreshCommandHandler(
                _cacheMock.Object,
                _tokenServiceMock.Object,
                _uowMock.Object);
        }

        private User CreateTestUser()
        {
            var wallet = WalletAddress.Create("0x1234567890abcdef1234567890abcdef12345678");
            var email = Email.Create("test@example.com");
            return User.Register(wallet, email);
        }

        // The session is resolved from the cookie's refresh token via the reverse lookup.
        private void ArrangeActiveSession()
        {
            _cacheMock.Setup(x => x.GetAsync($"rtoken:{UsedRefreshToken}")).ReturnsAsync(UserId);
            _cacheMock.Setup(x => x.GetAsync($"refresh:{UserId}")).ReturnsAsync(UsedRefreshToken);
        }

        private static RefreshCommand Command() => new(UsedRefreshToken, TokenJti, UsedAccessToken);

        [Fact]
        public async Task Handle_ValidRequest_ReturnsNewTokenDto()
        {
            var user = CreateTestUser();
            ArrangeActiveSession();
            _uowMock.Setup(x => x.Users.FindByIdAsync(UserId)).ReturnsAsync(user);
            _tokenServiceMock.Setup(x => x.GenerateAccessToken(user)).ReturnsAsync("new-access-token");
            _tokenServiceMock.Setup(x => x.GenerateRefreshToken()).Returns("new-refresh-token");
            _tokenServiceMock.Setup(x => x.GetRemainingTtl(UsedAccessToken)).Returns(TimeSpan.FromMinutes(10));

            var result = await _sut.Handle(Command(), CancellationToken.None);

            result.Should().NotBeNull();
            result.AccessToken.Should().Be("new-access-token");
            result.RefreshToken.Should().Be("new-refresh-token");
        }

        [Fact]
        public async Task Handle_RotatesReverseLookup()
        {
            var user = CreateTestUser();
            ArrangeActiveSession();
            _uowMock.Setup(x => x.Users.FindByIdAsync(UserId)).ReturnsAsync(user);
            _tokenServiceMock.Setup(x => x.GenerateAccessToken(user)).ReturnsAsync("nat");
            _tokenServiceMock.Setup(x => x.GenerateRefreshToken()).Returns("nrt");
            _tokenServiceMock.Setup(x => x.GetRemainingTtl(It.IsAny<string>())).Returns(TimeSpan.FromMinutes(5));

            await _sut.Handle(Command(), CancellationToken.None);

            _cacheMock.Verify(x => x.DeleteAsync($"rtoken:{UsedRefreshToken}"), Times.Once);
            _cacheMock.Verify(x => x.SetAsync($"rtoken:nrt", UserId, It.IsAny<TimeSpan>()), Times.Once);
        }

        [Fact]
        public async Task Handle_UnknownRefreshToken_ThrowsUnauthorizedException()
        {
            // No reverse lookup → the cookie doesn't map to any session.
            _cacheMock.Setup(x => x.GetAsync($"rtoken:{UsedRefreshToken}")).ReturnsAsync((string?)null);

            var act = () => _sut.Handle(Command(), CancellationToken.None);

            await act.Should().ThrowAsync<UnauthorizedException>()
                .Where(e => e.ErrorCode == ErrorCodes.Unauthorized);
        }

        [Fact]
        public async Task Handle_RefreshTokenMismatch_ThrowsUnauthorizedException()
        {
            // Cookie maps to a user, but it's no longer the active token (rotated away).
            _cacheMock.Setup(x => x.GetAsync($"rtoken:{UsedRefreshToken}")).ReturnsAsync(UserId);
            _cacheMock.Setup(x => x.GetAsync($"refresh:{UserId}")).ReturnsAsync("different-token");

            var act = () => _sut.Handle(Command(), CancellationToken.None);

            await act.Should().ThrowAsync<UnauthorizedException>()
                .Where(e => e.ErrorCode == ErrorCodes.Unauthorized);
        }

        [Fact]
        public async Task Handle_UserNotFound_ThrowsUnauthorizedException()
        {
            ArrangeActiveSession();
            _uowMock.Setup(x => x.Users.FindByIdAsync(UserId)).ReturnsAsync((User?)null);

            var act = () => _sut.Handle(Command(), CancellationToken.None);

            await act.Should().ThrowAsync<UnauthorizedException>()
                .Where(e => e.ErrorCode == ErrorCodes.Unauthorized);
        }

        [Fact]
        public async Task Handle_ValidRefresh_BlacklistsOldAccessToken()
        {
            var user = CreateTestUser();
            var remainingTtl = TimeSpan.FromMinutes(15);
            ArrangeActiveSession();
            _uowMock.Setup(x => x.Users.FindByIdAsync(UserId)).ReturnsAsync(user);
            _tokenServiceMock.Setup(x => x.GenerateAccessToken(user)).ReturnsAsync("nat");
            _tokenServiceMock.Setup(x => x.GenerateRefreshToken()).Returns("nrt");
            _tokenServiceMock.Setup(x => x.GetRemainingTtl(UsedAccessToken)).Returns(remainingTtl);

            await _sut.Handle(Command(), CancellationToken.None);

            _cacheMock.Verify(x => x.SetAsync($"blacklist:jti:{TokenJti}", "revoke", remainingTtl), Times.Once);
        }

        [Fact]
        public async Task Handle_CookieOnly_NoBearer_StillRefreshes()
        {
            // Reload case: no jti / access token, just the cookie.
            var user = CreateTestUser();
            ArrangeActiveSession();
            _uowMock.Setup(x => x.Users.FindByIdAsync(UserId)).ReturnsAsync(user);
            _tokenServiceMock.Setup(x => x.GenerateAccessToken(user)).ReturnsAsync("nat");
            _tokenServiceMock.Setup(x => x.GenerateRefreshToken()).Returns("nrt");

            var result = await _sut.Handle(new RefreshCommand(UsedRefreshToken), CancellationToken.None);

            result.AccessToken.Should().Be("nat");
            // No access token provided → no blacklist write.
            _cacheMock.Verify(x => x.SetAsync(It.Is<string>(k => k.StartsWith("blacklist:")), It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never);
        }
    }
}
