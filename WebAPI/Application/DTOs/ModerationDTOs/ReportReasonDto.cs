namespace Application.DTOs.ModerationDTOs
{
    /// <summary>A report's content as shown to the campaign creator during their appeal — the
    /// accusation (reason + when + handling status). The reporter's identity is intentionally
    /// omitted so reporters cannot be targeted for retaliation.</summary>
    public class ReportReasonDto
    {
        public string Reason { get; set; } = null!;
        /// <summary>Supporting-evidence URLs/CIDs (images or PDFs) the reporter attached.</summary>
        public IReadOnlyList<string> Documents { get; set; } = [];
        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
