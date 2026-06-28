using System.Security.Cryptography;
using Application.DTOs.AuthDTOs;
using Application.Interfaces.Services;
using Domain.Constants;
using MediatR;

namespace Application.Features.Auth.Commands.SiweNonce
{
    public class GenerateSiweNonceCommandHandler : IRequestHandler<GenerateSiweNonceCommand, SiweNonceDto>
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        private const int NonceLength = 17;

        private readonly ICacheService _cache;

        public GenerateSiweNonceCommandHandler(ICacheService cache) => _cache = cache;

        public async Task<SiweNonceDto> Handle(GenerateSiweNonceCommand request, CancellationToken ct)
        {
            var nonce = GenerateNonce();
            var issuedAt = DateTime.UtcNow;
            var expiry = TimeSpan.FromMinutes(AuthConstants.SiweNonceExpiryMinutes);

            await _cache.SetAsync($"{AuthConstants.SiweNonceKeyPrefix}{nonce}", "1", expiry);

            return new SiweNonceDto
            {
                Nonce = nonce,
                IssuedAt = issuedAt,
                ExpiresAt = issuedAt.Add(expiry)
            };
        }

        private static string GenerateNonce()
        {
            Span<char> buffer = stackalloc char[NonceLength];
            for (var i = 0; i < NonceLength; i++)
                buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            return new string(buffer);
        }
    }
}
