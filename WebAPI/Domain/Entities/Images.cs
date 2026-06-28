using Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Images : AuditableBaseEntity
    {
        public Guid CampaignId { get; set; }
        public Campaign? Campaign { get; set; }
        public string Url { get; set; } = string.Empty;
    }
}
