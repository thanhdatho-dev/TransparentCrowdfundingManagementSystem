namespace API.Models.Requests.Campaigns
{
    public class SubmitAppealRequest
    {
        public string Content { get; set; } = null!;
        /// <summary>Optional supporting-document URLs/CIDs (evidence) uploaded via /media/upload.</summary>
        public List<string>? Documents { get; set; }
    }
}
