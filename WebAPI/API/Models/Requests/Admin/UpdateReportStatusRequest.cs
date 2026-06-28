namespace API.Models.Requests.Admin
{
    /// <summary>New report status: REVIEWING | RESOLVED | REJECTED.</summary>
    public class UpdateReportStatusRequest
    {
        public string Status { get; set; } = null!;
    }
}
