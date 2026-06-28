namespace Application.Interfaces.Blockchain
{
    /// <summary>
    /// Signs and sends OWNER-ONLY platform operations with the secured owner key.
    /// This is the only place the backend signs on-chain writes — never user money txs.
    /// </summary>
    public interface IOwnerTransactionService
    {
        Task<string> BanCampaignAsync(int chainId, string campaignAddress, CancellationToken ct = default);
        Task<string> PauseAsync(int chainId, CancellationToken ct = default);
        Task<string> UnpauseAsync(int chainId, CancellationToken ct = default);

        /// <summary>DEV faucet: mint MockUSDT on <paramref name="chainId"/> to an address (the test
        /// token's mint is public; the owner key just pays gas). Returns the mint tx hash.</summary>
        Task<string> MintTestUsdtAsync(int chainId, string to, System.Numerics.BigInteger amount, CancellationToken ct = default);
    }
}
