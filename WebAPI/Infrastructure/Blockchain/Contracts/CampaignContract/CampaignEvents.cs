using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.CampaignContract
{
    // Events emitted by each Campaign clone (log.Address identifies the campaign).

    [Event("Donated")]
    public class DonatedEventDTO : IEventDTO
    {
        [Parameter("address", "donor", 1, true)] public string Donor { get; set; } = null!;
        [Parameter("uint256", "amount", 2, false)] public BigInteger Amount { get; set; }
    }

    [Event("CampaignStateChange")]
    public class CampaignStateChangeEventDTO : IEventDTO
    {
        [Parameter("address", "campaign", 1, true)] public string Campaign { get; set; } = null!;
        [Parameter("uint256", "fundedAmount", 2, false)] public BigInteger FundedAmount { get; set; }
        [Parameter("uint8", "state", 3, false)] public byte State { get; set; }
    }

    [Event("NewProposalCreated")]
    public class NewProposalCreatedEventDTO : IEventDTO
    {
        [Parameter("uint256", "id", 1, true)] public BigInteger Id { get; set; }
        [Parameter("uint256", "startAt", 2, false)] public BigInteger StartAt { get; set; }
        [Parameter("uint256", "endAt", 3, false)] public BigInteger EndAt { get; set; }
    }

    [Event("ProposalStateChange")]
    public class ProposalStateChangeEventDTO : IEventDTO
    {
        [Parameter("uint256", "id", 1, true)] public BigInteger Id { get; set; }
        [Parameter("uint8", "state", 2, false)] public byte State { get; set; }
    }

    [Event("ProposalExecuted")]
    public class ProposalExecutedEventDTO : IEventDTO
    {
        [Parameter("uint256", "id", 1, true)] public BigInteger Id { get; set; }
        [Parameter("uint256", "amount", 2, false)] public BigInteger Amount { get; set; }
    }

    [Event("Voted")]
    public class VotedEventDTO : IEventDTO
    {
        [Parameter("uint256", "proposalId", 1, true)] public BigInteger ProposalId { get; set; }
        [Parameter("address", "donor", 2, false)] public string Donor { get; set; } = null!;
        [Parameter("bool", "isFor", 3, false)] public bool IsFor { get; set; }
    }
}
