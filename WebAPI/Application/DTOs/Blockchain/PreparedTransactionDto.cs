namespace Application.DTOs.Blockchain
{
    /// <summary>
    /// An unsigned transaction payload the frontend hands to MetaMask to sign.
    /// The backend never signs user money-moving txs.
    /// </summary>
    public class PreparedTransactionDto
    {
        public string To { get; set; } = null!;
        public string Data { get; set; } = null!;
        public string Value { get; set; } = "0x0";
        public int ChainId { get; set; }
    }
}
