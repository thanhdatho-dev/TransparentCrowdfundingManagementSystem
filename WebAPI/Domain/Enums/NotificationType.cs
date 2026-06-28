namespace Domain.Enums
{
    /// <summary>
    /// The notifiable events on the platform. Numbers map 1:1 to the spec's case table; keep them
    /// stable (persisted on every <see cref="Entities.Notification"/> row).
    /// </summary>
    public enum NotificationType
    {
        /// <summary>#1 A campaign's lifecycle state changed (web2 or effective on-chain state).</summary>
        CampaignStateChanged = 1,

        /// <summary>#2 A campaign received a new donation (to its creator).</summary>
        NewDonation = 2,

        /// <summary>#3 A new spending proposal was opened on a campaign (to its donors).</summary>
        NewProposal = 3,

        /// <summary>#4 A new activity/blog update was published on a campaign (to its donors).</summary>
        NewCampaignUpdate = 4,

        /// <summary>#5 A proposal's state changed (to the campaign's donors).</summary>
        ProposalStateChanged = 5,

        /// <summary>#6 An admin updated the status of a report the user filed.</summary>
        ReportStatusChanged = 6,

        /// <summary>#7 A new campaign is awaiting review (to admins).</summary>
        CampaignPendingReview = 7,

        /// <summary>#8 A new report was filed about a campaign (to admins).</summary>
        ReportFiled = 8,

        /// <summary>#9 An admin opened a 24h appeal window on a reported campaign (to its creator).</summary>
        AppealWindowOpened = 9,

        /// <summary>#10 A creator submitted an appeal (to admins).</summary>
        AppealSubmitted = 10,

        /// <summary>#11 An admin resolved an appeal — accepted or rejected (to its creator).</summary>
        AppealResolved = 11
    }
}
