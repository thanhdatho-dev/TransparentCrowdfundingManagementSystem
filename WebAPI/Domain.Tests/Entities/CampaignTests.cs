using System.Numerics;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using FluentAssertions;

namespace Domain.Tests.Entities
{
    public class CampaignTests
    {
        private const string Creator = "0x1111111111111111111111111111111111111111";
        private const string Clone = "0x2222222222222222222222222222222222222222";
        private static readonly BigInteger Target = 1000 * OnChainConstants.OneUsdt;

        private static Campaign Draft() => Campaign.CreateDraft(
            Creator, "Title", "Story", CampaignCategory.Medical, Target, DateTime.UtcNow.AddDays(30), OnChainConstants.SepoliaChainId);

        // ---- CreateDraft ----

        [Fact]
        public void CreateDraft_ValidData_StartsInDraftWithLowercasedCreator()
        {
            var c = Campaign.CreateDraft("0xABCDEF1111111111111111111111111111111111",
                "T", "D", CampaignCategory.Education, Target, DateTime.UtcNow.AddDays(10), OnChainConstants.SepoliaChainId);

            c.Web2Status.Should().Be(CampaignWeb2Status.DRAFT);
            c.ModerationStatus.Should().Be(CampaignModerationStatus.NONE);
            c.CreatorWalletAddress.Should().Be("0xabcdef1111111111111111111111111111111111");
        }

        [Fact]
        public void CreateDraft_SetsCreatorAudit_ButLeavesModifiedAuditNull()
        {
            // A fresh draft has a creator but no modifier yet — so the LastModifiedBy column
            // MUST be nullable (regression: a NOT NULL column rejected the insert).
            var c = Draft();

            c.CreatedBy.Should().Be(Creator.ToLowerInvariant());
            c.LastModified.Should().BeNull();
            c.LastModifiedBy.Should().BeNull();
        }

        [Fact]
        public void UpdateDraft_StampsLastModifiedBy()
        {
            var c = Draft();

            c.UpdateDraft("Edited", null, null, null, null);

            c.LastModifiedBy.Should().Be(Creator.ToLowerInvariant());
            c.LastModified.Should().NotBeNull();
        }

        [Fact]
        public void CreateDraft_TargetBelowMinimum_Throws()
        {
            var act = () => Campaign.CreateDraft(Creator, "T", "D", CampaignCategory.Medical,
                OnChainConstants.MinFundingTarget - 1, DateTime.UtcNow.AddDays(10), OnChainConstants.SepoliaChainId);

            act.Should().Throw<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidFundingTarget);
        }

        // ---- UpdateDraft ----

        [Fact]
        public void UpdateDraft_NullFields_LeaveValuesUnchanged()
        {
            var c = Draft();

            c.UpdateDraft(title: null, description: null, category: null, fundingTarget: null, endFundingAt: null);

            c.Title.Should().Be("Title");
            c.Description.Should().Be("Story");
            c.Category.Should().Be(CampaignCategory.Medical);
            c.FundingTarget.Should().Be(Target);
        }

        [Fact]
        public void UpdateDraft_ProvidedFields_AreApplied()
        {
            var c = Draft();
            var newTarget = 2000 * OnChainConstants.OneUsdt;

            c.UpdateDraft("New", "NewDesc", CampaignCategory.Hardship, newTarget, DateTime.UtcNow.AddDays(5));

            c.Title.Should().Be("New");
            c.Description.Should().Be("NewDesc");
            c.Category.Should().Be(CampaignCategory.Hardship);
            c.FundingTarget.Should().Be(newTarget);
        }

        [Fact]
        public void UpdateDraft_TargetBelowMinimum_Throws()
        {
            var c = Draft();

            var act = () => c.UpdateDraft(null, null, null, OnChainConstants.MinFundingTarget - 1, null);

            act.Should().Throw<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidFundingTarget);
        }

        [Fact]
        public void UpdateDraft_WhenPending_Throws()
        {
            var c = Draft();
            c.Submit(); // → PENDING

            var act = () => c.UpdateDraft("X", null, null, null, null);

            act.Should().Throw<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public void UpdateDraft_WhenRejected_IsAllowed()
        {
            var c = Draft();
            c.Submit();
            c.Reject("admin", "no good");

            var act = () => c.UpdateDraft("Edited", null, null, null, null);

            act.Should().NotThrow();
            c.Title.Should().Be("Edited");
        }

        // ---- ReplaceImages ----

        [Fact]
        public void ReplaceImages_SetsOrderedImages()
        {
            var c = Draft();

            c.ReplaceImages(["a.png", "b.png", "c.png"]);

            c.Images.Should().HaveCount(3);
            c.Images.Select(i => i.Url).Should().ContainInOrder("a.png", "b.png", "c.png");
            c.Images.Select(i => i.SortOrder).Should().ContainInOrder(0, 1, 2);
        }

        [Fact]
        public void ReplaceImages_ClearsExistingFirst()
        {
            var c = Draft();
            c.ReplaceImages(["old.png"]);

            c.ReplaceImages(["new.png"]);

            c.Images.Should().ContainSingle().Which.Url.Should().Be("new.png");
        }

        // ---- Lifecycle ----

        [Fact]
        public void Submit_FromDraft_GoesPending()
        {
            var c = Draft();
            c.Submit();
            c.Web2Status.Should().Be(CampaignWeb2Status.PENDING);
        }

        [Fact]
        public void Approve_FromPending_GoesVerifiedAndRecordsReviewer()
        {
            var c = Draft();
            c.Submit();

            c.Approve("admin-1");

            c.Web2Status.Should().Be(CampaignWeb2Status.VERIFIED);
            c.ReviewedBy.Should().Be("admin-1");
            c.ReviewedAt.Should().NotBeNull();
        }

        [Fact]
        public void Approve_WhenNotPending_Throws()
        {
            var c = Draft(); // DRAFT, not PENDING

            var act = () => c.Approve("admin");

            act.Should().Throw<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        [Fact]
        public void Reject_FromPending_GoesRejectedWithReason()
        {
            var c = Draft();
            c.Submit();

            c.Reject("admin", "spam");

            c.Web2Status.Should().Be(CampaignWeb2Status.REJECTED);
            c.RejectionReason.Should().Be("spam");
        }

        [Fact]
        public void LinkOnChain_FromVerified_PublishesAndMirrorsParams()
        {
            var c = Draft();
            c.Submit();
            c.Approve("admin");

            var end = DateTime.UtcNow.AddDays(20);
            c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow, end);

            c.Web2Status.Should().Be(CampaignWeb2Status.PUBLISHED);
            c.OnChainAddress.Should().Be(Clone.ToLowerInvariant());
            c.QuorumPercent.Should().Be(60);
            c.ChainState.Should().Be(CampaignState.FUNDING);
            c.PublishedAt.Should().NotBeNull();
        }

        [Fact]
        public void LinkOnChain_WhenNotVerified_Throws()
        {
            var c = Draft(); // DRAFT

            var act = () => c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow, DateTime.UtcNow.AddDays(1));

            act.Should().Throw<BusinessRuleViolationException>()
                .Where(e => e.ErrorCode == ErrorCodes.InvalidCampaignStatus);
        }

        // ---- Moderation ----

        [Fact]
        public void MarkReported_FromNone_GoesReported()
        {
            var c = Draft();
            c.MarkReported();
            c.ModerationStatus.Should().Be(CampaignModerationStatus.REPORTED);
        }

        [Fact]
        public void MarkReported_WhenUnderAppeal_IsNoOp()
        {
            var c = Draft();
            c.OpenAppealWindow("admin", TimeSpan.FromHours(24));

            c.MarkReported();

            c.ModerationStatus.Should().Be(CampaignModerationStatus.UNDER_APPEAL);
        }

        [Fact]
        public void OpenAppealWindow_SetsDeadlineAndStatus()
        {
            var c = Draft();
            var before = DateTime.UtcNow;

            c.OpenAppealWindow("admin", TimeSpan.FromHours(24));

            c.ModerationStatus.Should().Be(CampaignModerationStatus.UNDER_APPEAL);
            c.AppealDeadline.Should().BeOnOrAfter(before.AddHours(24).AddSeconds(-5));
        }

        [Fact]
        public void Suspend_SetsSuspended()
        {
            var c = Draft();
            c.Suspend("admin");
            c.ModerationStatus.Should().Be(CampaignModerationStatus.SUSPENDED);
        }

        [Fact]
        public void RestoreModeration_ClearsSuspensionAndDeadline()
        {
            var c = Draft();
            c.OpenAppealWindow("admin", TimeSpan.FromHours(24));
            c.Suspend("admin");

            c.RestoreModeration("admin");

            c.ModerationStatus.Should().Be(CampaignModerationStatus.NONE);
            c.AppealDeadline.Should().BeNull();
        }

        // ---- Auto-suspend gating ----

        [Fact]
        public void IsAutoSuspendDue_PastDeadlineNoMarker_IsTrue()
        {
            var c = Draft();
            c.OpenAppealWindow("admin", TimeSpan.FromHours(-1)); // deadline already passed

            c.IsAutoSuspendDue(DateTime.UtcNow).Should().BeTrue();
        }

        [Fact]
        public void IsAutoSuspendDue_AfterMarked_IsFalse()
        {
            var c = Draft();
            c.OpenAppealWindow("admin", TimeSpan.FromHours(-1));

            c.MarkBanned();

            c.IsAutoSuspendDue(DateTime.UtcNow).Should().BeFalse();
            c.SuspensionRequestedAt.Should().NotBeNull();
        }

        [Fact]
        public void IsAutoSuspendDue_BeforeDeadline_IsFalse()
        {
            var c = Draft();
            c.OpenAppealWindow("admin", TimeSpan.FromHours(24));

            c.IsAutoSuspendDue(DateTime.UtcNow).Should().BeFalse();
        }

        // ---- EffectiveState lazy transitions ----

        [Fact]
        public void EffectiveState_FundingPastEndUnderTarget_IsFail()
        {
            var c = Draft();
            c.Submit();
            c.Approve("admin");
            c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-1));

            c.EffectiveState(DateTime.UtcNow).Should().Be(CampaignState.FAIL);
        }

        [Fact]
        public void EffectiveState_FundingBeforeEnd_StaysFunding()
        {
            var c = Draft();
            c.Submit();
            c.Approve("admin");
            c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow, DateTime.UtcNow.AddDays(5));

            c.EffectiveState(DateTime.UtcNow).Should().Be(CampaignState.FUNDING);
        }

        // ---- Full chain reconciliation ----

        [Fact]
        public void SyncFromChain_OverwritesMirrorWithChainTruth()
        {
            var c = Draft();
            c.Submit();
            c.Approve("admin");
            c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow, DateTime.UtcNow.AddDays(10));

            var start = DateTime.UtcNow.AddDays(-1);
            var end = DateTime.UtcNow.AddDays(5);
            var deadline = end.AddDays(365);

            c.SyncFromChain(
                state: CampaignState.ACTIVE, fundingTarget: 2000, fundedAmount: 1500, spentAmount: 200,
                snapshot: 1500, quorumPercent: 70, startAt: start, endAt: end, spendingDeadline: deadline,
                donorCount: 12, proposalCount: 3);

            c.ChainState.Should().Be(CampaignState.ACTIVE);
            c.FundingTarget.Should().Be(2000);
            c.FundedAmount.Should().Be(1500);
            c.SpentAmount.Should().Be(200);
            c.Snapshot.Should().Be(1500);
            c.QuorumPercent.Should().Be(70);
            c.DonorCount.Should().Be(12);
            c.ProposalCount.Should().Be(3);
            c.SpendingDeadline.Should().Be(deadline);
        }

        [Fact]
        public void SyncFromChain_LeavesWeb2StatusUntouched()
        {
            var c = Draft();
            c.Submit();
            c.Approve("admin");
            c.LinkOnChain(11155111, Clone, Target, 60, DateTime.UtcNow, DateTime.UtcNow.AddDays(10));

            c.SyncFromChain(CampaignState.FAIL, Target, 10, 0, 0, 60,
                DateTime.UtcNow, DateTime.UtcNow.AddDays(1), null, 1, 0);

            c.Web2Status.Should().Be(CampaignWeb2Status.PUBLISHED); // web2 lifecycle is not chain-driven
        }

        // ---- Indexer increments ----

        [Fact]
        public void IndexDonation_AccumulatesAmountAndDonorCount()
        {
            var c = Draft();

            c.IndexDonation(100, isNewDonor: true, block: 10);
            c.IndexDonation(50, isNewDonor: false, block: 11);

            c.FundedAmount.Should().Be(150);
            c.DonorCount.Should().Be(1);
            c.LastIndexedBlock.Should().Be(11);
        }
    }
}
