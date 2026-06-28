namespace Application.DTOs.CampaignDTOs
{
    /// <summary>A campaign category and its live count of publicly listed campaigns.</summary>
    public class CategoryCountDto
    {
        public string Code { get; set; } = null!;
        public int Count { get; set; }
    }
}
