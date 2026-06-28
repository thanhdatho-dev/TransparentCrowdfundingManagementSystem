using System.Numerics;
using Application.Mappers;
using Domain.Entities;
using FluentAssertions;

namespace Application.Tests.Mappers
{
    /// <summary>
    /// Covers the proposal effective-state + quorum mapping (ActivityMappers.ToDto), which mirrors
    /// the campaign contract: quorum is met by PARTICIPATED weight (for + against) ≥ quorum% of the
    /// snapshot, then it's APPROVED iff the approve share exceeds the 60% approval threshold. The
    /// outcome resolves as soon as quorum is reached — not only after the voting window closes.
    /// </summary>
    public class ProposalMapperTests
    {
        private const int QuorumPercent = 60;        // required = snapshot * 60 / 100
        private static readonly BigInteger Snapshot = 1000; // → quorum threshold = 600 (participation)

        private static Proposal WithTally(BigInteger forVotes, BigInteger againstVotes, DateTime endAt)
        {
            var p = Proposal.Index(Guid.NewGuid(), 1, amount: 100, startAt: DateTime.UtcNow.AddDays(-1),
                endAt: endAt, ipfsCidsJson: "[]");
            p.UpdateTally(forVotes, againstVotes);
            return p;
        }

        [Fact]
        public void QuorumReached_WithSupermajorityApprove_ResolvesApproved_BeforeDeadline()
        {
            // 600 participated == quorum; 100% approve > 60% → APPROVED even though voting is still open.
            var p = WithTally(forVotes: 600, againstVotes: 0, endAt: DateTime.UtcNow.AddDays(2));

            var dto = p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow);

            dto.State.Should().Be("APPROVED");
            dto.ChainState.Should().Be("VOTING"); // raw state unchanged until on-chain finalize
        }

        [Fact]
        public void QuorumReached_AllAgainst_ResolvesFail_BeforeDeadline()
        {
            // The reported scenario: For 0 / Against 1000. Quorum met, 0% approve → FAIL immediately.
            var p = WithTally(forVotes: 0, againstVotes: 1000, endAt: DateTime.UtcNow.AddDays(2));

            var dto = p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow);

            dto.State.Should().Be("FAIL");
            dto.QuorumProgress.Should().Be(100); // participation (1000) well past the 600 threshold
        }

        [Fact]
        public void QuorumReached_ApproveShareBelowThreshold_ResolvesFail()
        {
            // 400/700 ≈ 57% approve — over quorum but under the 60% approval threshold → FAIL.
            var p = WithTally(forVotes: 400, againstVotes: 300, endAt: DateTime.UtcNow.AddDays(2));

            p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow).State.Should().Be("FAIL");
        }

        [Fact]
        public void QuorumNotReached_WindowOpen_StaysVoting()
        {
            var p = WithTally(forVotes: 100, againstVotes: 100, endAt: DateTime.UtcNow.AddDays(2));

            p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow).State.Should().Be("VOTING");
        }

        [Fact]
        public void QuorumNotReached_WindowClosed_ResolvesFail()
        {
            var p = WithTally(forVotes: 100, againstVotes: 100, endAt: DateTime.UtcNow.AddDays(-1));

            p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow).State.Should().Be("FAIL");
        }

        [Fact]
        public void QuorumProgress_CountsParticipation_NotApprovalsOnly()
        {
            // All-against still drives quorum progress (the bug was using forVotes only → 0%).
            var p = WithTally(forVotes: 0, againstVotes: 300, endAt: DateTime.UtcNow.AddDays(2));

            // 300 participated / 600 required = 50%.
            p.ToDto(QuorumPercent, Snapshot, DateTime.UtcNow).QuorumProgress.Should().Be(50);
        }
    }
}
