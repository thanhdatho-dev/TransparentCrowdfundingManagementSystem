using System.IdentityModel.Tokens.Jwt;
using System.Numerics;
using System.Security.Claims;
using System.Text;
using API.Models.Requests.Dev;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace API.Controllers
{
    /// <summary>
    /// DEVELOPMENT-ONLY helper for manual API testing. Mints a JWT with an arbitrary wallet,
    /// roles, and verification flags — bypassing the SIWE signature so [wallet]/[email]/[admin]
    /// endpoints can be exercised from Scalar/curl without a real wallet signature.
    /// Returns 404 outside the Development environment.
    /// NOTE: the [donor] policy still checks on-chain isDonor, so donor-gated endpoints
    /// (file report, prepare-vote) require a wallet that has actually donated on-chain.
    /// </summary>
    [Route("api/dev")]
    [ApiController]
    public class DevController(IConfiguration config, IWebHostEnvironment env) : ControllerBase
    {
        private readonly IConfiguration _config = config;
        private readonly IWebHostEnvironment _env = env;

        /// <summary>Mint a bearer token for manual testing. Dev only.</summary>
        [HttpPost("token")]
        public IActionResult MintToken([FromBody] DevTokenRequest request)
        {
            if (!_env.IsDevelopment())
                return NotFound();

            var wallet = string.IsNullOrWhiteSpace(request.Wallet)
                ? "0x1111111111111111111111111111111111111111"
                : request.Wallet.ToLowerInvariant();
            var userId = string.IsNullOrWhiteSpace(request.UserId) ? Guid.NewGuid().ToString() : request.UserId;
            var minutes = request.ExpiresMinutes is > 0 ? request.ExpiresMinutes.Value : 720;
            var roles = request.Roles ?? [];

            // Mirrors TokenService's claim shape so the JwtBearer + policy stack treats it identically.
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(AuthConstants.WalletClaim, wallet),
                new(AuthConstants.WalletVerifiedClaim, "true"),
                new(AuthConstants.EmailVerifiedClaim, request.EmailVerified ? "true" : "false"),
            };
            if (!string.IsNullOrWhiteSpace(request.Email))
                claims.Add(new Claim(ClaimTypes.Email, request.Email));
            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:SigningKey"]!));
            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(minutes),
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature),
                Issuer = _config["JWT:Issuer"],
                Audience = _config["JWT:Audience"]
            };

            var handler = new JwtSecurityTokenHandler();
            var accessToken = handler.WriteToken(handler.CreateToken(descriptor));

            return Ok(new
            {
                accessToken,
                tokenType = "Bearer",
                wallet,
                userId,
                roles,
                emailVerified = request.EmailVerified,
                expiresAt = descriptor.Expires
            });
        }

        /// <summary>Mint MockUSDT to a wallet so it can donate. Dev only; MockUSDT.mint is a public faucet.</summary>
        [HttpPost("faucet")]
        public async Task<IActionResult> Faucet(
            [FromBody] DevFaucetRequest request, [FromServices] IOwnerTransactionService owner, CancellationToken ct)
        {
            if (!_env.IsDevelopment())
                return NotFound();
            if (string.IsNullOrWhiteSpace(request.Wallet))
                return BadRequest(new { message = "Vui lòng cung cấp địa chỉ ví." });

            var whole = request.AmountUsdt is > 0 ? request.AmountUsdt.Value : 10_000;
            var baseUnits = new BigInteger(whole) * 1_000_000; // 6-decimal USDT
            var txHash = await owner.MintTestUsdtAsync(request.ChainId, request.Wallet, baseUnits, ct);

            return Ok(new { txHash, mintedUsdt = whole, to = request.Wallet });
        }
    }
}
