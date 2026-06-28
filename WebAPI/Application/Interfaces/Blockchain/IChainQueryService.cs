using System.Numerics;
using Domain.Enums;

namespace Application.Interfaces.Blockchain
{
    /// <summary>Read-only on-chain queries used to pre-validate prepare-* requests. Each query targets a
    /// specific <paramref name="chainId"/> (a campaign lives on exactly one chain).</summary>
    public interface IChainQueryService
    {
        Task<CampaignState> GetCampaignStateAsync(int chainId, string campaignAddress, CancellationToken ct = default);
        Task<BigInteger> GetAllowanceAsync(int chainId, string owner, string spender, CancellationToken ct = default);
        Task<BigInteger> GetUsdtBalanceAsync(int chainId, string owner, CancellationToken ct = default);

        /// <summary>On-chain donor check used by the [donor] authorization policy.</summary>
        Task<bool> IsDonorAsync(int chainId, string campaignAddress, string account, CancellationToken ct = default);

        /// <summary>The CrowdFundingPlatform's current owner (the deployer) on the primary chain. Used to
        /// elevate that wallet to Admin on sign-in. Cached after the first read — owner changes are rare.
        /// The deployer is the same wallet across chains, so the primary chain is authoritative here.</summary>
        Task<string> GetPlatformOwnerAsync(CancellationToken ct = default);
    }
}
