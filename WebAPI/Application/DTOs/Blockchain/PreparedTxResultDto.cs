namespace Application.DTOs.Blockchain
{
    /// <summary>
    /// Generic prepare-* result. For two-step (ERC20 approve) flows <see cref="NeedsApproval"/>
    /// is true and <see cref="Approve"/> is the approve tx to sign first; otherwise just
    /// <see cref="Transaction"/>.
    /// </summary>
    public class PreparedTxResultDto
    {
        public bool NeedsApproval { get; set; }
        public PreparedTransactionDto? Approve { get; set; }
        public PreparedTransactionDto Transaction { get; set; } = null!;
    }
}
