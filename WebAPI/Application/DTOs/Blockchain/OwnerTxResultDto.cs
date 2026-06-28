namespace Application.DTOs.Blockchain
{
    /// <summary>Result of an owner-signed on-chain operation (e.g. suspend) — the dispatched tx hash.</summary>
    public class OwnerTxResultDto
    {
        public string TxHash { get; set; } = null!;
    }
}
