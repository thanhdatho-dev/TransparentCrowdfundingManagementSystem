using Application.DTOs.AuthDTOs;
using Application.Exceptions;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Interfaces.Repositories;
using MediatR;


namespace Application.Features.Auth.Commands.Refresh
{
    public class RefreshCommandHandler : IRequestHandler<RefreshCommand, TokenDto>
    {
        private readonly ICacheService _cache;
        private readonly ITokenService _tokenService;
        private readonly IUnitOfWork _uow;

        public RefreshCommandHandler(ICacheService cache, ITokenService tokenService, IUnitOfWork uow)
        {
            _cache = cache;
            _tokenService = tokenService;
            _uow = uow;
        }

        public async Task<TokenDto> Handle(RefreshCommand request, CancellationToken cancellationToken)
        {
            // Resolve the session from the cookie alone: a reverse lookup maps the refresh token to
            // its owner, so refresh works on page reload and after the access token has expired
            // (when no bearer/userId is available on the request).
            var userId = await _cache.GetAsync($"rtoken:{request.UsedRefreshToken}");
            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedException("Bạn không có quyền thực hiện thao tác này.", ErrorCodes.Unauthorized);

            // The token must still be the active one for that user (rotation guard).
            var refreshToken = await _cache.GetAsync($"refresh:{userId}");
            if (string.IsNullOrEmpty(refreshToken) || request.UsedRefreshToken != refreshToken)
                throw new UnauthorizedException("Bạn không có quyền thực hiện thao tác này.", ErrorCodes.Unauthorized);

            var user = await _uow.Users.FindByIdAsync(userId)
                ?? throw new UnauthorizedException("Bạn không có quyền thực hiện thao tác này.", ErrorCodes.Unauthorized);

            var expiry = TimeSpan.FromDays(AuthConstants.RefreshTokenExpiryDays);
            var expiryTime = DateTime.UtcNow.Add(expiry);
            var newAccessToken = await _tokenService.GenerateAccessToken(user).ConfigureAwait(false);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            // Blacklist the old access token's jti — only when the caller still holds a live one.
            if (!string.IsNullOrEmpty(request.TokenJti) && !string.IsNullOrEmpty(request.UsedAccessToken))
            {
                var remainingTtl = _tokenService.GetRemainingTtl(request.UsedAccessToken);
                if (remainingTtl > TimeSpan.Zero)
                    await _cache.SetAsync($"blacklist:jti:{request.TokenJti}", "revoke", remainingTtl);
            }

            // Rotate both the forward (user→token) and reverse (token→user) mappings.
            await _cache.DeleteAsync($"refresh:{userId}");
            await _cache.DeleteAsync($"rtoken:{request.UsedRefreshToken}");
            await _cache.SetAsync($"refresh:{userId}", newRefreshToken, expiry);
            await _cache.SetAsync($"rtoken:{newRefreshToken}", userId, expiry);

            return new TokenDto
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                RefreshTokenExiryTime = expiryTime
            };
        }
    }
}
