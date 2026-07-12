using System.Numerics;
using Domain.Constants;
using Domain.Entities.Common;
using Domain.Enums;
using Domain.Events;
using Domain.Exceptions.DomainExceptions;

namespace Domain.Entities
{
    /// <summary>
    /// Aggregate root that fuses the off-chain product/moderation record (web2) with a
    /// cached mirror of the on-chain Campaign clone. The chain is the source of truth for
    /// money/state; these mirror fields are kept up to date by the indexer.
    /// </summary>
    public class Campaign : AuditableBaseEntity
    {
        // ---- Web2 product / metadata ----
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public CampaignCategory Category { get; private set; }
        public string CreatorWalletAddress { get; private set; } = string.Empty;
        public CampaignWeb2Status Web2Status { get; private set; }
        public CampaignModerationStatus ModerationStatus { get; private set; }
        public string? RejectionReason { get; private set; }
        public string? ReviewedBy { get; private set; }
        public DateTime? ReviewedAt { get; private set; }
        public DateTime? PublishedAt { get; private set; }
        public DateTime? AppealDeadline { get; private set; }
        /// <summary>Set once the auto-suspend worker has dispatched the on-chain suspend tx (prevents re-firing).</summary>
        public DateTime? SuspensionRequestedAt { get; private set; }

        // ---- On-chain mirror (null/zero until published + linked) ----
        /// <summary>The chain this campaign lives on (set at link time). 0 until linked.
        /// Lets one backend + DB serve campaigns across multiple chains.</summary>
        public int ChainId { get; private set; }
        public string? OnChainAddress { get; private set; }
        public CampaignState ChainState { get; private set; } = CampaignState.FUNDING;
        public BigInteger FundingTarget { get; private set; }
        public BigInteger FundedAmount { get; private set; }
        public BigInteger SpentAmount { get; private set; }
        public BigInteger Snapshot { get; private set; }
        public int QuorumPercent { get; private set; }
        public DateTime? StartAt { get; private set; }
        public DateTime? EndAt { get; private set; }
        public DateTime? SpendingDeadline { get; private set; }
        public int DonorCount { get; private set; }
        public int ProposalCount { get; private set; }
        public long LastIndexedBlock { get; private set; }

        // ---- Navigation ----
        public IList<CampaignImage> Images { get; private set; } = [];
        public IList<Donation> Donations { get; private set; } = [];
        public IList<Proposal> Proposals { get; private set; } = [];

        private Campaign() { } // EF

        public static Campaign CreateDraft(
            string creatorWalletAddress,
            string title,
            string description,
            CampaignCategory category,
            BigInteger fundingTarget,
            DateTime endFundingAt,
            int chainId)
        {
            if (fundingTarget < OnChainConstants.MinFundingTarget)
                throw new BusinessRuleViolationException(
                    "Mục tiêu gây quỹ tối thiểu là 100 USDT.", ErrorCodes.InvalidFundingTarget);
            if (!OnChainConstants.IsSupportedChain(chainId))
                throw new BusinessRuleViolationException(
                    "Mạng lưới nhận quyên góp không được hỗ trợ.", ErrorCodes.InvalidCampaignStatus);

            return new Campaign
            {
                CreatorWalletAddress = creatorWalletAddress.ToLowerInvariant(),
                Title = title,
                Description = description,
                Category = category,
                FundingTarget = fundingTarget,
                EndAt = endFundingAt,
                // The network the creator picks to receive donations on. The campaign isn't on-chain
                // yet (no OnChainAddress), but this drives the publish target chain.
                ChainId = chainId,
                Web2Status = CampaignWeb2Status.DRAFT,
                ModerationStatus = CampaignModerationStatus.NONE,
                Created = DateTime.UtcNow,
                CreatedBy = creatorWalletAddress.ToLowerInvariant()
            };
        }

        /// <summary>Edit a draft (DRAFT/REJECTED only). Null args leave the field unchanged.</summary>
        public void UpdateDraft(string? title, string? description, CampaignCategory? category, BigInteger? fundingTarget, DateTime? endFundingAt, int? chainId = null)
        {
            if (Web2Status is not (CampaignWeb2Status.DRAFT or CampaignWeb2Status.REJECTED))
                throw new BusinessRuleViolationException(
                    "Chỉ chiến dịch ở trạng thái bản nháp hoặc bị từ chối mới có thể chỉnh sửa.", ErrorCodes.InvalidCampaignStatus);

            if (title is not null) Title = title;
            if (description is not null) Description = description;
            if (category is { } c) Category = c;
            if (fundingTarget is { } target)
            {
                if (target < OnChainConstants.MinFundingTarget)
                    throw new BusinessRuleViolationException(
                        "Mục tiêu gây quỹ tối thiểu là 100 USDT.", ErrorCodes.InvalidFundingTarget);
                FundingTarget = target;
            }
            if (endFundingAt is { } end) EndAt = end;
            if (chainId is { } cid)
            {
                if (!OnChainConstants.IsSupportedChain(cid))
                    throw new BusinessRuleViolationException(
                        "Mạng lưới nhận quyên góp không được hỗ trợ.", ErrorCodes.InvalidCampaignStatus);
                ChainId = cid;
            }
            Touch(CreatorWalletAddress);
        }

        /// <summary>Guard before a creator deletes their own draft: only campaigns that live
        /// purely off-chain (never published) may be removed. Once linked on-chain a campaign
        /// holds donor funds + an immutable history and must persist. Allows DRAFT, PENDING,
        /// REJECTED and VERIFIED (approved-but-unpublished) to be withdrawn.</summary>
        public void EnsureDeletable()
        {
            if (Web2Status == CampaignWeb2Status.PUBLISHED || OnChainAddress is not null)
                throw new BusinessRuleViolationException(
                    "Không thể xóa chiến dịch đã được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);
        }

        public void ReplaceImages(IEnumerable<string> urls)
        {
            Images.Clear();
            var order = 0;
            foreach (var url in urls)
                Images.Add(CampaignImage.Create(url, order++));
        }

        // ---- Web2 lifecycle ----
        public void Submit()
        {
            if (Web2Status is not (CampaignWeb2Status.DRAFT or CampaignWeb2Status.REJECTED))
                throw new BusinessRuleViolationException(
                    "Chỉ chiến dịch ở trạng thái bản nháp hoặc bị từ chối mới có thể gửi duyệt.",
                    ErrorCodes.InvalidCampaignStatus);
            Web2Status = CampaignWeb2Status.PENDING;
            RejectionReason = null;
            Touch(CreatorWalletAddress);
            // #7 → admins: a new campaign is awaiting review.
            RaiseDomainEvent(new CampaignPendingReviewEvent(Id, Title, CreatorWalletAddress));
        }

        public void Approve(string adminId)
        {
            EnsurePending();
            Web2Status = CampaignWeb2Status.VERIFIED;
            ReviewedBy = adminId;
            ReviewedAt = DateTime.UtcNow;
            Touch(adminId);
            // #1 (web2) → creator: approved, ready to publish on-chain.
            RaiseDomainEvent(new CampaignWeb2StatusChangedEvent(
                Id, Title, CreatorWalletAddress, CampaignWeb2Status.VERIFIED, null));
        }

        public void Reject(string adminId, string reason)
        {
            EnsurePending();
            Web2Status = CampaignWeb2Status.REJECTED;
            RejectionReason = reason;
            ReviewedBy = adminId;
            ReviewedAt = DateTime.UtcNow;
            Touch(adminId);
            // #1 (web2) → creator: rejected with a reason.
            RaiseDomainEvent(new CampaignWeb2StatusChangedEvent(
                Id, Title, CreatorWalletAddress, CampaignWeb2Status.REJECTED, reason));
        }

        /// <summary>Bind the verified draft to its freshly published on-chain clone on <paramref name="chainId"/>.</summary>
        public void LinkOnChain(int chainId, string cloneAddress, BigInteger fundingTarget, int quorumPercent, DateTime startAt, DateTime endAt)
        {
            if (Web2Status != CampaignWeb2Status.VERIFIED)
                throw new BusinessRuleViolationException(
                    "Chiến dịch cần được phê duyệt trước khi phát hành on-chain.",
                    ErrorCodes.InvalidCampaignStatus);

            ChainId = chainId;
            OnChainAddress = cloneAddress.ToLowerInvariant();
            FundingTarget = fundingTarget;
            QuorumPercent = quorumPercent;
            StartAt = startAt;
            EndAt = endAt;
            ChainState = CampaignState.FUNDING;
            Web2Status = CampaignWeb2Status.PUBLISHED;
            PublishedAt = DateTime.UtcNow;
            Touch(CreatorWalletAddress);
        }

        // ---- Moderation ----
        public void MarkReported()
        {
            if (ModerationStatus == CampaignModerationStatus.NONE)
                ModerationStatus = CampaignModerationStatus.REPORTED;
        }

        public void OpenAppealWindow(string adminId, TimeSpan window)
        {
            ModerationStatus = CampaignModerationStatus.UNDER_APPEAL;
            AppealDeadline = DateTime.UtcNow.Add(window);
            Touch(adminId);
            // #9 → creator: a window is open to appeal before auto-suspension.
            RaiseDomainEvent(new AppealWindowOpenedEvent(Id, Title, CreatorWalletAddress, AppealDeadline.Value));
        }

        /// <summary>Suspend the campaign — a reversible web2 hide; on-chain funds are untouched.</summary>
        public void Suspend(string adminId)
        {
            ModerationStatus = CampaignModerationStatus.SUSPENDED;
            Touch(adminId);
        }

        // Report-driven auto-suspend policy (a reversible web2 hide + open for appeal). Reporters are
        // paying donors, one active report each (Sybil-resistant), so a modest rate carries weight.
        // Hybrid so neither tiny nor huge campaigns misbehave:
        //   floor  — never fire on 1–2 reporters (kills small-N griefing);
        //   rate   — 10% of donors is a genuine broad-concern signal;
        //   cap    — a large absolute count protects mega-campaigns without waiting for the full 10%.
        public const int AutoSuspendMinReporters = 3;
        public const int AutoSuspendPercent = 10;
        public const int AutoSuspendAbsoluteCap = 25;

        /// <summary>Auto-suspend (a reversible web2 hide) and open the campaign for appeal once donor
        /// reports carry enough weight (see the policy constants). No-op unless currently REPORTED —
        /// leaves clean, admin-driven (UNDER_APPEAL) and terminal (SUSPENDED/BANNED) campaigns untouched.
        /// Suspended campaigns are appealable at any time, so no deadline is set. Returns true if it fired.</summary>
        public bool TryAutoSuspendForReports(int activeReporterCount, int donorCount)
        {
            if (ModerationStatus != CampaignModerationStatus.REPORTED) return false;
            if (donorCount <= 0) return false;

            // Floor first: below it, leave to manual admin review.
            if (activeReporterCount < AutoSuspendMinReporters) return false;
            // Then either the 10% rate (integer-safe) or the absolute escalation cap.
            var meetsRate = activeReporterCount * 100 >= donorCount * AutoSuspendPercent;
            var meetsCap = activeReporterCount >= AutoSuspendAbsoluteCap;
            if (!meetsRate && !meetsCap) return false;

            ModerationStatus = CampaignModerationStatus.SUSPENDED;
            AppealDeadline = null; // suspended ⇒ appealable anytime, no deadline
            Touch("auto-moderation");
            RaiseDomainEvent(new CampaignAutoSuspendedEvent(
                Id, Title, CreatorWalletAddress, activeReporterCount, donorCount));
            return true;
        }

        public void RestoreModeration(string adminId)
        {
            ModerationStatus = CampaignModerationStatus.NONE;
            AppealDeadline = null;
            Touch(adminId);
        }

        /// <summary>True when the appeal window has elapsed with no appeal and suspension hasn't been requested.</summary>
        public bool IsAutoSuspendDue(DateTime utcNow) =>
            ModerationStatus == CampaignModerationStatus.UNDER_APPEAL
            && SuspensionRequestedAt is null
            && AppealDeadline is { } deadline && utcNow >= deadline;

        /// <summary>Record that the on-chain banCampaign tx was dispatched: stamp the idempotency marker
        /// (so the worker won't re-fire) and move the moderation overlay to its terminal BANNED.</summary>
        public void MarkBanned()
        {
            SuspensionRequestedAt = DateTime.UtcNow;
            ModerationStatus = CampaignModerationStatus.BANNED;
            Touch("auto-ban-worker");
        }

        // ---- Indexer incremental updates (applied per event, idempotency enforced by caller) ----

        /// <summary>From the platform's CampaignPublished: record the on-chain funding params.</summary>
        public void IndexPublished(BigInteger fundingTarget, long block)
        {
            FundingTarget = fundingTarget;
            if (block > LastIndexedBlock) LastIndexedBlock = block;
        }

        /// <summary>From a Donated event: accumulate funded amount and donor count.</summary>
        public void IndexDonation(BigInteger amount, bool isNewDonor, long block)
        {
            FundedAmount += amount;
            if (isNewDonor) DonorCount++;
            if (block > LastIndexedBlock) LastIndexedBlock = block;
        }

        /// <summary>From a CampaignStateChange event: authoritative state + funded amount.</summary>
        public void IndexStateChange(CampaignState state, BigInteger fundedAmount, DateTime? activatedAtUtc, long block)
        {
            ChainState = state;
            FundedAmount = fundedAmount; // reconcile against the chain's value
            if (state == CampaignState.ACTIVE && activatedAtUtc is { } at && SpendingDeadline is null)
                SpendingDeadline = at.AddDays(365); // donors reclaim pro-rata after this if unspent
            if (block > LastIndexedBlock) LastIndexedBlock = block;
        }

        public void IndexProposalCreated(long block)
        {
            ProposalCount++;
            if (block > LastIndexedBlock) LastIndexedBlock = block;
        }

        /// <summary>From a ProposalExecuted event: funds released to the creator.</summary>
        public void IndexSpending(BigInteger amount, long block)
        {
            SpentAmount += amount;
            if (block > LastIndexedBlock) LastIndexedBlock = block;
        }

        // ---- Full reconciliation from the chain (getCampaignInfo) ----
        /// <summary>
        /// Overwrite the cached on-chain mirror with the authoritative snapshot read live from the
        /// Campaign contract. The chain is the source of truth, so this REPLACES (not increments)
        /// the mirror fields, healing any drift left by the incremental event indexer. Web2 fields
        /// and the indexer's <see cref="LastIndexedBlock"/> cursor are left untouched. Effective
        /// lifecycle (lazy FAIL/EXPIRED) is still derived at read time via <see cref="EffectiveState"/>.
        /// </summary>
        public void SyncFromChain(
            CampaignState state,
            BigInteger fundingTarget,
            BigInteger fundedAmount,
            BigInteger spentAmount,
            BigInteger snapshot,
            int quorumPercent,
            DateTime startAt,
            DateTime? endAt,
            DateTime? spendingDeadline,
            int donorCount,
            int proposalCount)
        {
            ChainState = state;
            FundingTarget = fundingTarget;
            FundedAmount = fundedAmount;
            SpentAmount = spentAmount;
            Snapshot = snapshot;
            QuorumPercent = quorumPercent;
            StartAt = startAt;
            if (endAt is { } e) EndAt = e;
            SpendingDeadline = spendingDeadline;
            DonorCount = donorCount;
            ProposalCount = proposalCount;
        }

        /// <summary>
        /// Effective state accounting for the chain's lazy transitions: a FUNDING campaign
        /// past <see cref="EndAt"/> with the target unmet is effectively FAIL; an ACTIVE one
        /// past <see cref="SpendingDeadline"/> is effectively EXPIRED — even if the chain
        /// still reports the old state until someone calls syncState().
        /// </summary>
        public CampaignState EffectiveState(DateTime utcNow)
        {
            if (ChainState == CampaignState.FUNDING && EndAt is { } end && utcNow >= end && FundedAmount < FundingTarget)
                return CampaignState.FAIL;
            if (ChainState == CampaignState.ACTIVE && SpendingDeadline is { } dl && utcNow >= dl)
                return CampaignState.EXPIRED;
            return ChainState;
        }

        /// <summary>
        /// Unified status for clients: the web2 phase (DRAFT/PENDING/REJECTED/PUBLISHABLE) while the
        /// campaign lives only in web2, then the effective on-chain state once PUBLISHED. Lets the
        /// frontend read a single field instead of combining <see cref="Web2Status"/> and
        /// <see cref="ChainState"/> itself. PUBLISHABLE is the client-facing name for the internal
        /// VERIFIED web2 status (admin-approved, ready to publish on-chain).
        /// </summary>
        public CampaignDisplayStatus DisplayStatus(DateTime utcNow) => Web2Status switch
        {
            CampaignWeb2Status.DRAFT => CampaignDisplayStatus.DRAFT,
            CampaignWeb2Status.PENDING => CampaignDisplayStatus.PENDING,
            CampaignWeb2Status.REJECTED => CampaignDisplayStatus.REJECTED,
            CampaignWeb2Status.VERIFIED => CampaignDisplayStatus.PUBLISHABLE,
            CampaignWeb2Status.PUBLISHED => EffectiveState(utcNow) switch
            {
                CampaignState.FAIL => CampaignDisplayStatus.FAIL,
                CampaignState.ACTIVE => CampaignDisplayStatus.ACTIVE,
                CampaignState.BANNED => CampaignDisplayStatus.BANNED,
                CampaignState.COMPLETED => CampaignDisplayStatus.COMPLETED,
                CampaignState.EXPIRED => CampaignDisplayStatus.EXPIRED,
                _ => CampaignDisplayStatus.FUNDING
            },
            _ => CampaignDisplayStatus.DRAFT
        };

        public bool IsPubliclyListable =>
            Web2Status == CampaignWeb2Status.PUBLISHED
            && ModerationStatus is not (CampaignModerationStatus.BANNED or CampaignModerationStatus.SUSPENDED);

        private void EnsurePending()
        {
            if (Web2Status != CampaignWeb2Status.PENDING)
                throw new BusinessRuleViolationException(
                    "Chiến dịch không ở trạng thái đang chờ duyệt.", ErrorCodes.InvalidCampaignStatus);
        }

        private void Touch(string by)
        {
            LastModified = DateTime.UtcNow;
            LastModifiedBy = by;
        }
    }
}
