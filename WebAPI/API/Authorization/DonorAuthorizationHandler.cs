using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace API.Authorization
{
    /// <summary>
    /// Resource-based [donor] guard: reads the route's campaign {address} and the caller's
    /// wallet claim, then checks <c>isDonor</c> on-chain. Resolves nothing → no Succeed (denied).
    /// </summary>
    public class DonorAuthorizationHandler : AuthorizationHandler<DonorRequirement>
    {
        private readonly IHttpContextAccessor _http;
        private readonly IChainQueryService _chain;
        private readonly ILogger<DonorAuthorizationHandler> _logger;

        public DonorAuthorizationHandler(
            IHttpContextAccessor http,
            IChainQueryService chain,
            ILogger<DonorAuthorizationHandler> logger)
        {
            _http = http;
            _chain = chain;
            _logger = logger;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, DonorRequirement requirement)
        {
            var wallet = context.User.FindFirst(AuthConstants.WalletClaim)?.Value;
            if (string.IsNullOrEmpty(wallet)) return;

            var address = _http.HttpContext?.Request.RouteValues["address"] as string;
            if (string.IsNullOrEmpty(address)) return;

            try
            {
                // The clone lives on exactly one chain; resolve it from the campaign record so the
                // isDonor view call hits the right network (this handler is a singleton, so the scoped
                // repository comes from the request services).
                var uow = _http.HttpContext!.RequestServices.GetRequiredService<IUnitOfWork>();
                var campaign = await uow.Campaigns.GetByAddressAsync(address);
                if (campaign is null || string.IsNullOrEmpty(campaign.OnChainAddress)) return;

                if (await _chain.IsDonorAsync(campaign.ChainId, address, wallet))
                    context.Succeed(requirement);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "isDonor check failed for {Wallet} on {Address}", wallet, address);
            }
        }
    }
}
