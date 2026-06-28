using Domain.Entities.Common;

namespace Domain.Entities
{
    public class CampaignImage : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public string Url { get; private set; } = string.Empty;
        public int SortOrder { get; private set; }

        private CampaignImage() { } // EF

        public static CampaignImage Create(string url, int sortOrder = 0)
            => new() { Url = url, SortOrder = sortOrder };
    }
}
