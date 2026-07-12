using System.Numerics;
using Application.Mappers;
using Domain.Entities;
using FluentAssertions;

namespace Application.Tests.Mappers
{
    /// <summary>
    /// Covers the proposal effective-state + approval-progress mapping (ActivityMappers.ToDto), which
    /// mirrors Campaign._syncProposalState: a proposal is APPROVED the instant FOR weight reaches the
    /// threshold (quorumPercent% of fundedAmount); it FAILs once approval is unreachable
    /// (fundedAmount − againstVotes &lt; required) or the window closes without approval. Against votes
    /// never count toward approval — only toward the unreachable/FAIL condition.
    /// </summary>
    public class ProposalMapperTests
    {
        private const int QuorumPercent = 60;          // required = funded * 60 / 100 = 600
        private static readonly BigInteger Funded = 1000;

        private static Proposal WithTally(BigInteger forVotes, BigInteger againstVotes, DateTime endAt)
        {
            var p = Proposal.Index(Guid.NewGuid(), 1, amount: 100, startAt: DateTime.UtcNow.AddDays(-1),
                endAt: endAt, ipfsCidsJson: "[]");
            p.UpdateTally(forVotes, againstVotes);
            return p;
        }

        [Fact]
        public void ForVotesReachThreshold_ResolvesApproved_BeforeDeadline()
        {
            // forVotes 600 ≥ 600 required → APPROVED even though the voting window is still open.
            var p = WithTally(forVotes: 600, againstVotes: 0, endAt: DateTime.UtcNow.AddDays(2));

            var dto = p.ToDto(QuorumPercent, Funded, DateTime.UtcNow);

            dto.State.Should().Be("APPROVED");
            dto.ChainState.Should().Be("VOTING"); // raw state unchanged until on-chain finalize
            dto.QuorumProgress.Should().Be(60);   // 600 FOR / 1000 funded = 60% share = the threshold
        }

        [Fact]
        public void AllAgainst_ApprovalUnreachable_ResolvesFail()
        {
            // For 0 / Against 1000: max possible forVotes (1000 − 1000 = 0) < 600 → FAIL immediately.
            var p = WithTally(forVotes: 0, againstVotes: 1000, endAt: DateTime.UtcNow.AddDays(2));

            var dto = p.ToDto(QuorumPercent, Funded, DateTime.UtcNow);

            dto.State.Should().Be("FAIL");
            dto.QuorumProgress.Should().Be(0); // no FOR votes → 0% toward approval
        }

        [Fact]
        public void AgainstMakesApprovalUnreachable_ResolvesFail()
        {
            // Against 500: max forVotes = 1000 − 500 = 500 < 600 required → can never pass → FAIL.
            var p = WithTally(forVotes: 0, againstVotes: 500, endAt: DateTime.UtcNow.AddDays(2));

            p.ToDto(QuorumPercent, Funded, DateTime.UtcNow).State.Should().Be("FAIL");
        }

        [Fact]
        public void BelowThreshold_StillReachable_WindowOpen_StaysVoting()
        {
            // For 400, Against 300: not yet approved (400 < 600) but still reachable
            // (1000 − 300 = 700 ≥ 600) and the window is open → VOTING. (The old participation model
            // wrongly resolved this to FAIL.)
            var p = WithTally(forVotes: 400, againstVotes: 300, endAt: DateTime.UtcNow.AddDays(2));

            p.ToDto(QuorumPercent, Funded, DateTime.UtcNow).State.Should().Be("VOTING");
        }

        [Fact]
        public void BelowThreshold_WindowClosed_ResolvesFail()
        {
            var p = WithTally(forVotes: 100, againstVotes: 100, endAt: DateTime.UtcNow.AddDays(-1));

            p.ToDto(QuorumPercent, Funded, DateTime.UtcNow).State.Should().Be("FAIL");
        }

        [Fact]
        public void ApprovalShare_IsForVotesOverFunded_NotOverVotesCast()
        {
            // 300 FOR / 1000 funded = 30% share (compared to the 60% threshold). The 200 against votes
            // do NOT change the approval share — it's against fundedAmount, not against total votes cast.
            var p = WithTally(forVotes: 300, againstVotes: 200, endAt: DateTime.UtcNow.AddDays(2));

            p.ToDto(QuorumPercent, Funded, DateTime.UtcNow).QuorumProgress.Should().Be(30);
        }
    }
}
