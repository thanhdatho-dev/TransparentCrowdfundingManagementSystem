using System.Numerics;
using System.Text;
using Application.Interfaces.Blockchain;
using Domain.Enums;
using Infrastructure.Blockchain.Contracts.CampaignContract;
using Nethereum.Contracts;
using Nethereum.RPC.Eth.DTOs;

namespace Infrastructure.Blockchain.Services
{
    /// <summary>
    /// Reads the campaign clone's struct getters (getCampaignInfo / getProposals) via view calls
    /// and maps them into provider-agnostic Application models. View calls have no block-range
    /// limit, so this is safe on the free RPC tier. The Web3 client + confirmation lag come from the
    /// requested chain's <see cref="ChainContext"/>.
    /// </summary>
    public class ChainSyncReader : IChainSyncReader
    {
        private readonly IChainRegistry _registry;

        public ChainSyncReader(IChainRegistry registry) => _registry = registry;

        public async Task<long> GetLatestConfirmedBlockAsync(int chainId, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            var head = await chain.Web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(false);
            return (long)head.Value - chain.Options.ConfirmationBlocks;
        }

        public async Task<IReadOnlyList<ChainVote>> GetVotedEventsAsync(
            int chainId, string campaignAddress, long fromBlock, long toBlock, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var ev = web3.Eth.GetEvent<VotedEventDTO>(campaignAddress);
            var logs = await ev.GetAllChangesAsync(
                ev.CreateFilterInput(new BlockParameter((ulong)fromBlock), new BlockParameter((ulong)toBlock)))
                .ConfigureAwait(false);

            var blockTimes = new Dictionary<long, DateTime>();
            var result = new List<ChainVote>(logs.Count);
            foreach (var log in logs)
            {
                var block = (long)log.Log.BlockNumber.Value;
                if (!blockTimes.TryGetValue(block, out var at))
                {
                    var b = await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber
                        .SendRequestAsync(new BlockParameter((ulong)block)).ConfigureAwait(false);
                    at = DateTimeOffset.FromUnixTimeSeconds((long)b.Timestamp.Value).UtcDateTime;
                    blockTimes[block] = at;
                }
                result.Add(new ChainVote(
                    ProposalId: (long)log.Event.ProposalId,
                    Voter: log.Event.Donor,
                    IsFor: log.Event.IsFor,
                    BlockNumber: block,
                    TxHash: log.Log.TransactionHash,
                    VotedAt: at));
            }
            return result;
        }

        public async Task<IReadOnlyList<ChainDonationLog>> GetDonatedEventsAsync(
            int chainId, string campaignAddress, long fromBlock, long toBlock, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var ev = web3.Eth.GetEvent<DonatedEventDTO>(campaignAddress);
            var logs = await ev.GetAllChangesAsync(
                ev.CreateFilterInput(new BlockParameter((ulong)fromBlock), new BlockParameter((ulong)toBlock)))
                .ConfigureAwait(false);

            var blockTimes = new Dictionary<long, DateTime>();
            var result = new List<ChainDonationLog>(logs.Count);
            foreach (var log in logs)
            {
                var block = (long)log.Log.BlockNumber.Value;
                if (!blockTimes.TryGetValue(block, out var at))
                {
                    var b = await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber
                        .SendRequestAsync(new BlockParameter((ulong)block)).ConfigureAwait(false);
                    at = DateTimeOffset.FromUnixTimeSeconds((long)b.Timestamp.Value).UtcDateTime;
                    blockTimes[block] = at;
                }
                result.Add(new ChainDonationLog(
                    Donor: log.Event.Donor,
                    Amount: log.Event.Amount,
                    BlockNumber: block,
                    LogIndex: (int)log.Log.LogIndex.Value,
                    TxHash: log.Log.TransactionHash,
                    DonatedAt: at));
            }
            return result;
        }

        public async Task<IReadOnlyList<ChainDonationLog>> GetDonatedEventsByTxAsync(
            int chainId, string campaignAddress, string txHash, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var receipt = await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txHash).ConfigureAwait(false);
            if (receipt is null) return []; // not mined yet

            // The Donated event is emitted by the campaign clone — keep only logs from that address.
            var decoded = receipt.DecodeAllEvents<DonatedEventDTO>()
                .Where(l => string.Equals(l.Log.Address, campaignAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (decoded.Count == 0) return [];

            var block = (long)receipt.BlockNumber.Value;
            var b = await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber
                .SendRequestAsync(new BlockParameter((ulong)block)).ConfigureAwait(false);
            var at = DateTimeOffset.FromUnixTimeSeconds((long)b.Timestamp.Value).UtcDateTime;

            return decoded.Select(l => new ChainDonationLog(
                Donor: l.Event.Donor,
                Amount: l.Event.Amount,
                BlockNumber: block,
                LogIndex: (int)l.Log.LogIndex.Value,
                TxHash: receipt.TransactionHash,
                DonatedAt: at)).ToList();
        }

        public async Task<IReadOnlyList<ChainVote>> GetVotedEventsByTxAsync(
            int chainId, string campaignAddress, string txHash, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var receipt = await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txHash).ConfigureAwait(false);
            if (receipt is null) return []; // not mined yet

            var decoded = receipt.DecodeAllEvents<VotedEventDTO>()
                .Where(l => string.Equals(l.Log.Address, campaignAddress, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (decoded.Count == 0) return [];

            var block = (long)receipt.BlockNumber.Value;
            var b = await web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber
                .SendRequestAsync(new BlockParameter((ulong)block)).ConfigureAwait(false);
            var at = DateTimeOffset.FromUnixTimeSeconds((long)b.Timestamp.Value).UtcDateTime;

            return decoded.Select(l => new ChainVote(
                ProposalId: (long)l.Event.ProposalId,
                Voter: l.Event.Donor,
                IsFor: l.Event.IsFor,
                BlockNumber: block,
                TxHash: receipt.TransactionHash,
                VotedAt: at)).ToList();
        }

        public async Task<ChainCampaignInfo> GetCampaignInfoAsync(int chainId, string campaignAddress, CancellationToken ct = default)
        {
            var handler = _registry.Get(chainId).Web3.Eth.GetContractQueryHandler<GetCampaignInfoFunction>();
            var i = await handler.QueryDeserializingToObjectAsync<CampaignInfoOutputDTO>(
                new GetCampaignInfoFunction(), campaignAddress).ConfigureAwait(false);

            return new ChainCampaignInfo(
                State: (CampaignState)i.State,
                FundingTarget: i.FundingTarget,
                FundedAmount: i.FundedAmount,
                SpentAmount: i.SpentAmount,
                Snapshot: i.Snapshot,
                QuorumPercent: (int)i.QuorumPercent,
                StartAt: Unix(i.StartAt)!.Value,
                EndAt: Unix(i.EndAt),
                SpendingDeadline: Unix(i.SpendingDeadline),
                DonorCount: (int)i.DonorCount,
                ProposalCount: (int)i.ProposalCount);
        }

        public async Task<IReadOnlyList<ChainProposal>> GetProposalsAsync(int chainId, string campaignAddress, CancellationToken ct = default)
        {
            var handler = _registry.Get(chainId).Web3.Eth.GetContractQueryHandler<GetProposalsFunction>();
            var output = await handler.QueryDeserializingToObjectAsync<GetProposalsOutputDTO>(
                new GetProposalsFunction(), campaignAddress).ConfigureAwait(false);

            return output.Proposals.Select(p => new ChainProposal(
                Id: (long)p.Id,
                Amount: p.Amount,
                ForVotes: p.ForVotes,
                AgainstVotes: p.AgainstVotes,
                StartAt: Unix(p.StartAt)!.Value,
                EndAt: Unix(p.EndAt)!.Value,
                IpfsCids: p.IpfsCID.Select(DecodeCid).ToList(),
                State: (ProposalState)p.State)).ToList();
        }

        public async Task<IReadOnlyList<ChainDonation>> GetDonationsAsync(int chainId, string campaignAddress, CancellationToken ct = default)
        {
            var handler = _registry.Get(chainId).Web3.Eth.GetContractQueryHandler<GetDonationsFunction>();
            var output = await handler.QueryDeserializingToObjectAsync<GetDonationsOutputDTO>(
                new GetDonationsFunction(), campaignAddress).ConfigureAwait(false);

            return output.Donations.Select(d => new ChainDonation(
                Donor: d.Donor,
                Amount: d.Amount,
                DonatedAt: Unix(d.DonatedAt) ?? DateTime.UnixEpoch)).ToList();
        }

        // The contract stores CIDs as bytes (UTF-8 of the CID string — matching how we encode them
        // in prepare-create-proposal). Fall back to hex if the bytes aren't valid UTF-8.
        private static string DecodeCid(byte[] bytes)
        {
            if (bytes is null || bytes.Length == 0) return string.Empty;
            try { return Encoding.UTF8.GetString(bytes); }
            catch (ArgumentException) { return "0x" + Convert.ToHexString(bytes).ToLowerInvariant(); }
        }

        private static DateTime? Unix(BigInteger seconds)
        {
            if (seconds <= BigInteger.Zero) return null;
            return DateTimeOffset.FromUnixTimeSeconds((long)seconds).UtcDateTime;
        }
    }
}
