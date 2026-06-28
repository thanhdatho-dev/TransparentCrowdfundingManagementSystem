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
    }
}
