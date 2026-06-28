using Domain.Enums;

namespace Domain.Interfaces.Repositories
{
    /// <summary>Filter for the public campaign discovery list.</summary>
    public sealed record CampaignListFilter
    {
        public CampaignState? State { get; init; }
        public CampaignCategory? Category { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 20;
    }
}
