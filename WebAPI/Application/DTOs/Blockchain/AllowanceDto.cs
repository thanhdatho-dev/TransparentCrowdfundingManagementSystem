namespace Application.DTOs.Blockchain
{
    /// <summary>Tells the UI whether an ERC20 approve step is needed. Amounts are base-unit strings.</summary>
    public class AllowanceDto
    {
        public string Required { get; set; } = "0";
        public string Current { get; set; } = "0";
        public bool NeedsApproval { get; set; }
    }
}
