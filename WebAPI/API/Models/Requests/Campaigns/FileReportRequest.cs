namespace API.Models.Requests.Campaigns
{
    public class FileReportRequest
    {
        public string Reason { get; set; } = null!;
        /// <summary>Optional supporting-evidence URLs/CIDs (images or PDFs) uploaded via /media/upload.</summary>
        public List<string>? Documents { get; set; }
    }
}
