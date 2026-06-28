namespace Application.DTOs.Blockchain
{
    /// <summary>
    /// Result of prepare-donate. ERC20 requires a two-step flow: if the donor's USDT
    /// allowance for the campaign is insufficient, an approve tx must be signed first.
    /// </summary>
    public class PrepareDonateResultDto
    {
        public bool NeedsApproval { get; set; }
        public PreparedTransactionDto? Approve { get; set; }
        public PreparedTransactionDto Donate { get; set; } = null!;
        /// <summary>Echoed amount in base units (6-decimal), as a string to avoid JS precision loss.</summary>
        public string Amount { get; set; } = null!;
    }
}
