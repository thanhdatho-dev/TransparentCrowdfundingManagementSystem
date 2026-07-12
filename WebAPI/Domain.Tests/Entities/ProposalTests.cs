using System.Numerics;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;

namespace Domain.Tests.Entities
{
    public class ProposalTests
    {
        private static Proposal New() =>
            Proposal.Index(Guid.NewGuid(), 1, BigInteger.Zero, DateTime.UtcNow, DateTime.UtcNow.AddDays(2), "[]");

        [Fact]
        public void Index_StartsInVotingWithGivenCids()
        {
            var p = Proposal.Index(Guid.NewGuid(), 5, 100, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "[\"a\"]");

            p.OnChainProposalId.Should().Be(5);
            p.State.Should().Be(ProposalState.VOTING);
            p.IpfsCidsJson.Should().Be("[\"a\"]");
        }

        [Fact]
        public void Reconcile_OverwritesAllChainFields()
        {
            var p = New();
            var start = DateTime.UtcNow.AddHours(-1);
            var end = DateTime.UtcNow.AddDays(3);

            p.Reconcile(amount: 500, forVotes: 300, againstVotes: 50,
                startAt: start, endAt: end, ipfsCidsJson: "[\"cid1\",\"cid2\"]", state: ProposalState.APPROVED);

            p.Amount.Should().Be(500);
            p.ForVotes.Should().Be(300);
            p.AgainstVotes.Should().Be(50);
            p.StartAt.Should().Be(start);
            p.EndAt.Should().Be(end);
            p.IpfsCidsJson.Should().Be("[\"cid1\",\"cid2\"]");
            p.State.Should().Be(ProposalState.APPROVED);
        }

        // ---- EffectiveState: mirrors the contract's lazy _syncProposalState (fundedAmount 1000, quorum 60% → required 600) ----

        [Fact]
        public void EffectiveState_OpenWindowUnderQuorum_StaysVoting()
        {
            var p = Voting(forVotes: 100, againstVotes: 0, endsInDays: 2);
            p.EffectiveState(1000, 60, DateTime.UtcNow).Should().Be(ProposalState.VOTING);
        }

        [Fact]
        public void EffectiveState_QuorumReached_IsApprovedEvenBeforeDeadline()
        {
            var p = Voting(forVotes: 600, againstVotes: 0, endsInDays: 2); // 600 ≥ required
            p.EffectiveState(1000, 60, DateTime.UtcNow).Should().Be(ProposalState.APPROVED);
        }

        [Fact]
        public void EffectiveState_DeadlinePassedWithoutQuorum_IsFail()
        {
            // Raw state still VOTING (lazy), but the window closed under quorum → effectively FAIL.
            var p = Voting(forVotes: 100, againstVotes: 0, endsInDays: -1);
            p.EffectiveState(1000, 60, DateTime.UtcNow).Should().Be(ProposalState.FAIL);
        }

        [Fact]
        public void EffectiveState_QuorumUnreachable_IsFailBeforeDeadline()
        {
            // fundedAmount − againstVotes = 1000 − 500 = 500 < required 600 → can never pass → FAIL early.
            var p = Voting(forVotes: 100, againstVotes: 500, endsInDays: 2);
            p.EffectiveState(1000, 60, DateTime.UtcNow).Should().Be(ProposalState.FAIL);
        }

        [Fact]
        public void EffectiveState_TerminalStatesPassThrough()
        {
            var executed = Voting(0, 0, 2);
            executed.SetState(ProposalState.EXECUTED);
            executed.EffectiveState(1000, 60, DateTime.UtcNow).Should().Be(ProposalState.EXECUTED);
        }

        private static Proposal Voting(BigInteger forVotes, BigInteger againstVotes, int endsInDays)
        {
            var p = Proposal.Index(Guid.NewGuid(), 1, 100, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(endsInDays), "[]");
            p.UpdateTally(forVotes, againstVotes);
            return p;
        }
    }
}
