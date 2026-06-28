namespace API.Models.Requests.Admin
{
    /// <summary>Admin's decision on a creator's appeal: accept (restore campaign) or reject.</summary>
    public class ResolveAppealRequest
    {
        public bool Accept { get; set; }
    }
}
