using Domain.Enums;

namespace Application.Common
{
    /// <summary>Maps the <see cref="CampaignCategory"/> enum to/from the API's snake_case codes.</summary>
    public static class CampaignCategoryCodes
    {
        private static readonly Dictionary<CampaignCategory, string> ToCode = new()
        {
            [CampaignCategory.Medical] = "medical",
            [CampaignCategory.Education] = "education",
            [CampaignCategory.DisasterRelief] = "disaster_relief",
            [CampaignCategory.Infrastructure] = "infrastructure",
            [CampaignCategory.Hardship] = "hardship",
        };

        private static readonly Dictionary<string, CampaignCategory> FromCode =
            ToCode.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

        public static string Code(this CampaignCategory category) => ToCode[category];

        public static CampaignCategory? TryParse(string? code)
            => code is not null && FromCode.TryGetValue(code, out var c) ? c : null;
    }
}
