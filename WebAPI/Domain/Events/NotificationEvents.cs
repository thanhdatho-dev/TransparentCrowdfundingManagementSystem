using Domain.Enums;

namespace Domain.Events
{
    // Domain events raised by web2/command-driven flows. Each is handled by an
    // INotificationHandler in the Application layer that fans out to the NotificationService.
    // (On-chain events — donation, on-chain state, proposals — are emitted explicitly from the
    // indexer instead, since that's where they're observed.)

    /// <summary>#7 A campaign was submitted for admin review (web2 PENDING).</summary>
    public sealed record CampaignPendingReviewEvent(
        Guid CampaignId,
        string Title,
        string CreatorWallet
    ) : BaseDomainEvent;

    /// <summary>#1 (web2) A campaign's web2 status changed by an admin (approved / rejected).</summary>
    public sealed record CampaignWeb2StatusChangedEvent(
        Guid CampaignId,
        string Title,
        string CreatorWallet,
        CampaignWeb2Status Status,
        string? Reason
    ) : BaseDomainEvent;

    /// <summary>#8 A donor filed a report about a campaign.</summary>
    public sealed record ReportFiledEvent(
        Guid ReportId,
        Guid CampaignId,
        string CampaignTitle,
        string ReporterWallet,
        string Reason
    ) : BaseDomainEvent;

    /// <summary>#6 An admin updated the status of a report.</summary>
    public sealed record ReportStatusChangedEvent(
        Guid ReportId,
        Guid CampaignId,
        string CampaignTitle,
        string ReporterWallet,
        ReportStatus Status
    ) : BaseDomainEvent;

    /// <summary>#4 A creator published a new activity/blog update on a campaign.</summary>
    public sealed record CampaignUpdatePublishedEvent(
        Guid UpdateId,
        Guid CampaignId,
        string CampaignTitle,
        string UpdateTitle
    ) : BaseDomainEvent;

    /// <summary>#9 An admin opened a 24h appeal window on a reported campaign → notify its creator.</summary>
    public sealed record AppealWindowOpenedEvent(
        Guid CampaignId,
        string Title,
        string CreatorWallet,
        DateTime Deadline
    ) : BaseDomainEvent;

    /// <summary>#9b A campaign was auto-suspended after reports reached the 5%-of-donors threshold →
    /// notify its creator that it's hidden and may be appealed (no deadline while suspended).</summary>
    public sealed record CampaignAutoSuspendedEvent(
        Guid CampaignId,
        string Title,
        string CreatorWallet,
        int ReportCount,
        int DonorCount
    ) : BaseDomainEvent;

    /// <summary>#10 A creator submitted an appeal → notify admins.</summary>
    public sealed record AppealSubmittedEvent(
        Guid AppealId,
        Guid CampaignId,
        string CampaignTitle,
        string CreatorWallet
    ) : BaseDomainEvent;

    /// <summary>#11 An admin resolved a creator's appeal (accepted / rejected) → notify the creator.</summary>
    public sealed record AppealResolvedEvent(
        Guid AppealId,
        Guid CampaignId,
        string CampaignTitle,
        string CreatorWallet,
        AppealStatus Status
    ) : BaseDomainEvent;
}
