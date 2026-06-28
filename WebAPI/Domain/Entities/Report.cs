using Domain.Entities.Common;
using Domain.Enums;
using Domain.Events;

namespace Domain.Entities
{
    /// <summary>A user report against a campaign. Reporter must be an on-chain donor (guarded at the API edge).</summary>
    public class Report : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public string ReporterWalletAddress { get; private set; } = string.Empty;
        public string Reason { get; private set; } = string.Empty;
        public ReportStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
        /// <summary>When an admin last changed the status. Null while still OPEN/unhandled.</summary>
        public DateTime? ReviewedAt { get; private set; }

        private Report() { } // EF

        public static Report Create(Guid campaignId, string reporter, string reason, string campaignTitle)
        {
            var report = new Report
            {
                Id = Guid.NewGuid(),
                CampaignId = campaignId,
                ReporterWalletAddress = reporter.ToLowerInvariant(),
                Reason = reason,
                Status = ReportStatus.OPEN,
                CreatedAt = DateTime.UtcNow
            };
            report.RaiseDomainEvent(new ReportFiledEvent(
                report.Id, campaignId, campaignTitle, report.ReporterWalletAddress, reason));
            return report;
        }

        /// <summary>Admin changes the handling status; fires the templated reporter notification (#6).</summary>
        public void UpdateStatus(ReportStatus status, string campaignTitle)
        {
            Status = status;
            ReviewedAt = DateTime.UtcNow;
            RaiseDomainEvent(new ReportStatusChangedEvent(
                Id, CampaignId, campaignTitle, ReporterWalletAddress, status));
        }
    }
}
