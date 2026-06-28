using Application.DTOs.AuthDTOs;
using Application.Interfaces.Blockchain;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Auth.Commands.SiweVerify
{
    public class SiweVerifyCommandHandler : IRequestHandler<SiweVerifyCommand, LoginDto>
    {
        private readonly ISiweMessageValidator _siwe;
        private readonly ICacheService _cache;
        private readonly IUnitOfWork _uow;
        private readonly ITokenService _tokenService;
        private readonly IChainQueryService _chain;
        private readonly ILogger<SiweVerifyCommandHandler> _logger;

        public SiweVerifyCommandHandler(
            ISiweMessageValidator siwe,
            ICacheService cache,
            IUnitOfWork uow,
            ITokenService tokenService,
            IChainQueryService chain,
            ILogger<SiweVerifyCommandHandler> logger)
        {
            _siwe = siwe;
            _cache = cache;
            _uow = uow;
            _tokenService = tokenService;
            _chain = chain;
            _logger = logger;
        }

        public async Task<LoginDto> Handle(SiweVerifyCommand request, CancellationToken ct)
        {
            // 1. Parse + verify the SIWE signature.
            var result = _siwe.Validate(request.Message, request.Signature);
            if (!result.IsValid)
                throw new BusinessRuleViolationException("Chữ ký SIWE không hợp lệ.", ErrorCodes.InvalidWallet);

            // 2. Nonce must exist (issued by /auth/nonce, not yet consumed, not expired).
            var nonceKey = $"{AuthConstants.SiweNonceKeyPrefix}{result.Nonce}";
            if (!await _cache.ExistsAsync(nonceKey))
                throw new BusinessRuleViolationException("Mã nonce SIWE không hợp lệ hoặc đã hết hạn.", ErrorCodes.InvalidWallet);

            // 3. Honor the message's own expiry if present.
            if (result.ExpiresAt is { } expiresAt && expiresAt < DateTime.UtcNow)
                throw new BusinessRuleViolationException("Thông điệp SIWE đã hết hạn.", ErrorCodes.InvalidWallet);

            // 4. Consume the nonce (single use).
            await _cache.DeleteAsync(nonceKey);

            // 5. Find or auto-provision a wallet-only account.
            var wallet = WalletAddress.Create(result.Address);
            var user = await _uow.Users.FindByNameAsync(wallet.Value);
            if (user is null)
            {
                await _uow.Users.CreateAsync(User.RegisterWithWallet(wallet));
                user = await _uow.Users.FindByNameAsync(wallet.Value)
                    ?? throw new BusinessRuleViolationException("Không thể tạo tài khoản.", ErrorCodes.InvalidWallet);
            }

            // 5b. Elevate the platform deployer/owner to Admin. This is the ONLY way the Admin role
            // is granted — whoever owns the CrowdFundingPlatform on-chain is the platform admin.
            // A chain hiccup must never block sign-in, so failures are swallowed (retried next login).
            try
            {
                var owner = await _chain.GetPlatformOwnerAsync(ct).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(owner) &&
                    string.Equals(owner, wallet.Value, StringComparison.OrdinalIgnoreCase) &&
                    await _uow.Users.AddToRoleAsync(wallet.Value, AuthConstants.AdminRole))
                {
                    // Bust the cached role set so the token minted below reflects the new Admin role.
                    await _cache.DeleteAsync($"roles:{user.Id}");
                    _logger.LogInformation("Granted Admin role to platform owner {Wallet}.", wallet.Value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Admin elevation check failed for {Wallet}; continuing sign-in.", wallet.Value);
            }

            // 6. Issue tokens (wallet now verified).
            var accessToken = await _tokenService.GenerateAccessToken(user).ConfigureAwait(false);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var expiry = TimeSpan.FromDays(AuthConstants.RefreshTokenExpiryDays);
            var expiryTime = DateTime.UtcNow.Add(expiry);

            await _cache.DeleteAsync($"refresh:{user.Id}");
            await _cache.SetAsync($"refresh:{user.Id}", refreshToken, expiry);
            // Reverse lookup so /auth/refresh can resolve the session from the cookie alone
            // (page reload / expired access token — no bearer available).
            await _cache.SetAsync($"rtoken:{refreshToken}", user.Id.ToString(), expiry);

            return new LoginDto
            {
                UserId = user.Id,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiryRefreshTokenTime = expiryTime
            };
        }
    }
}
