using System.Text.Json;
using Application.Interfaces.Blockchain;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Transactions.Commands.TrackTransaction
{
    public class TrackTransactionCommandHandler : IRequestHandler<TrackTransactionCommand, Unit>
    {
        // TxType strings the client sends (see useTxRunner / DonatePanel / ProposalPanel).
        private const string DonateType = "donate";
        private const string ProposalType = "proposal";
        private const string VoteType = "vote";

        private readonly IUnitOfWork _uow;
        private readonly IChainSyncReader _reader;
        private readonly ILogger<TrackTransactionCommandHandler> _logger;

        public TrackTransactionCommandHandler(
            IUnitOfWork uow, IChainSyncReader reader, ILogger<TrackTransactionCommandHandler> logger)
        {
            _uow = uow;
            _reader = reader;
            _logger = logger;
        }

        public async Task<Unit> Handle(TrackTransactionCommand request, CancellationToken ct)
        {
            // Idempotent: re-tracking the same hash is a no-op for the status row.
            var existing = await _uow.Transactions.GetByHashAsync(request.TxHash, ct);
            if (existing is null)
            {
                var tx = new IndexedTransaction
                {
                    TxHash = request.TxHash.ToLowerInvariant(),
                    Type = request.Type,
                    Status = TransactionStatus.PENDING,
                    FromAddress = request.FromAddress.ToLowerInvariant(),
                    CampaignAddress = request.CampaignAddress?.ToLowerInvariant(),
                    CreatedAt = DateTime.UtcNow
                };

                await _uow.Transactions.AddAsync(tx);
                await _uow.SaveChangesAsync();
            }

            // Index the just-confirmed activity immediately so the UI reflects it right away instead of
            // waiting up to a reconciler cycle (~60s): a donation row (with real tx hash) for the
            // supporters list, or the new proposal so donors can vote. Best-effort — any failure here
            // must never break tx tracking; the reconciler stays the safety net. Runs even if the status
            // row already existed (a retried track must still get indexed).
            if (!string.IsNullOrWhiteSpace(request.CampaignAddress))
            {
                try
                {
                    switch (request.Type?.ToLowerInvariant())
                    {
                        case DonateType:
                            await IndexDonationFromTxAsync(request.CampaignAddress!, request.TxHash, ct);
                            break;
                        case ProposalType:
                            await IndexNewProposalsAsync(request.CampaignAddress!, ct);
                            break;
                        case VoteType:
                            await IndexVoteFromTxAsync(request.CampaignAddress!, request.TxHash, ct);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Immediate index after {Type} tx {Tx} failed; the reconciler will backfill it.",
                        request.Type, request.TxHash);
                }
            }

            return Unit.Value;
        }

        /// <summary>Decode the <c>Donated</c> event(s) from the donor's tx and persist authoritative
        /// donation rows (real hash). Idempotent via the (campaign, tx, logIndex) dedup, so it never
        /// double-inserts against the forward indexer or the reconciler.</summary>
        private async Task IndexDonationFromTxAsync(string campaignAddress, string txHash, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(campaignAddress, ct);
            if (campaign?.OnChainAddress is null) return;

            var events = await _reader.GetDonatedEventsByTxAsync(campaign.ChainId, campaign.OnChainAddress, txHash, ct);
            var added = false;
            foreach (var d in events)
            {
                var hash = d.TxHash.ToLowerInvariant();
                if (await _uow.Donations.ExistsByTxAsync(campaign.Id, hash, d.LogIndex, ct)) continue;
                await _uow.Donations.AddAsync(Donation.Index(
                    campaign.Id, campaign.OnChainAddress, d.Donor, d.Amount, d.DonatedAt, hash, d.BlockNumber, d.LogIndex), ct);
                added = true;
            }
            if (added) await _uow.SaveChangesAsync();
        }

        /// <summary>Insert any not-yet-indexed proposals for the campaign, read live from getProposals
        /// (the just-created one is included the instant the tx confirms). Dedup by (campaign, onChainId);
        /// tally/state updates of existing proposals are left to the reconciler.</summary>
        private async Task IndexNewProposalsAsync(string campaignAddress, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(campaignAddress, ct);
            if (campaign?.OnChainAddress is null) return;

            var chainProposals = await _reader.GetProposalsAsync(campaign.ChainId, campaign.OnChainAddress, ct);
            var added = false;
            foreach (var cp in chainProposals)
            {
                if (await _uow.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, cp.Id, ct) is not null) continue;

                var cidsJson = JsonSerializer.Serialize(cp.IpfsCids);
                var proposal = Proposal.Index(campaign.Id, cp.Id, cp.Amount, cp.StartAt, cp.EndAt, cidsJson);
                proposal.Reconcile(cp.Amount, cp.ForVotes, cp.AgainstVotes, cp.StartAt, cp.EndAt, cidsJson, cp.State);
                await _uow.Proposals.AddAsync(proposal, ct);
                added = true;
            }
            if (added) await _uow.SaveChangesAsync();
        }

        /// <summary>Record the voter's vote from their just-confirmed tx (Voted event) AND refresh the
        /// proposal's running tally from the chain — so both the voter's "đã bỏ phiếu" row and the
        /// proposal's forVotes/againstVotes (and thus the quorum %) update immediately, no ~60s
        /// reconciler wait. Vote weight = the voter's donations to this campaign (frozen at activation),
        /// matching the indexer/reconciler. Dedup by (proposal, voter).</summary>
        private async Task IndexVoteFromTxAsync(string campaignAddress, string txHash, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(campaignAddress, ct);
            if (campaign?.OnChainAddress is null) return;

            var votes = await _reader.GetVotedEventsByTxAsync(campaign.ChainId, campaign.OnChainAddress, txHash, ct);
            if (votes.Count == 0) return;

            // Authoritative tallies for the affected proposal(s) — one view call covers them all.
            var chainProposals = await _reader.GetProposalsAsync(campaign.ChainId, campaign.OnChainAddress, ct);
            var changed = false;

            foreach (var v in votes)
            {
                // Tracked fetch so the tally update below persists.
                var proposal = await _uow.Proposals.GetForUpdateAsync(campaign.Id, v.ProposalId, ct);
                if (proposal is null) continue; // proposal not indexed yet — reconciler will backfill both

                // 1) The voter's own row (hides the vote button / shows "đã bỏ phiếu"), dedup (proposal, voter).
                var voter = v.Voter.ToLowerInvariant();
                if (!await _uow.Proposals.HasVotedAsync(proposal.Id, voter, ct))
                {
                    var weight = await _uow.Donations.SumByCampaignAndDonorAsync(campaign.Id, voter, ct);
                    await _uow.Proposals.AddVoteAsync(
                        Vote.Index(proposal.Id, campaign.Id, voter, v.IsFor, weight, v.VotedAt, v.TxHash), ct);
                    changed = true;
                }

                // 2) The proposal's running tally + state from the chain (drives the quorum %).
                var cp = chainProposals.FirstOrDefault(p => p.Id == v.ProposalId);
                if (cp is not null)
                {
                    var cidsJson = JsonSerializer.Serialize(cp.IpfsCids);
                    proposal.Reconcile(cp.Amount, cp.ForVotes, cp.AgainstVotes, cp.StartAt, cp.EndAt, cidsJson, cp.State);
                    changed = true;
                }
            }

            if (changed) await _uow.SaveChangesAsync();
        }
    }
}
