using Application.Exceptions;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Campaigns.Commands.LinkCampaign
{
    public class LinkCampaignCommandHandler : IRequestHandler<LinkCampaignCommand, Unit>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITempMediaStorage _temp;
        private readonly IMediaStorage _permanent;
        private readonly ILogger<LinkCampaignCommandHandler> _logger;

        public LinkCampaignCommandHandler(
            IUnitOfWork uow, ITempMediaStorage temp, IMediaStorage permanent, ILogger<LinkCampaignCommandHandler> logger)
        {
            _uow = uow;
            _temp = temp;
            _permanent = permanent;
            _logger = logger;
        }

        public async Task<Unit> Handle(LinkCampaignCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdWithImagesAsync(request.DraftId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            // Publish is the moment draft images become permanent: promote each staged temp image to
            // IPFS (so only actually-published campaigns consume pins), then point the record at the
            // permanent URLs. Best-effort per image — a pin failure keeps the served temp url rather
            // than blocking a campaign that is already live on-chain.
            await PromoteDraftImagesAsync(campaign, ct);

            // The chain is the source of truth; the indexer reconciles exact funding params from
            // events. We seed with the draft's values + the platform's default quorum.
            campaign.LinkOnChain(
                request.ChainId,
                request.CloneAddress,
                campaign.FundingTarget,
                OnChainConstants.DefaultQuorumPercent,
                DateTime.UtcNow,
                campaign.EndAt ?? DateTime.UtcNow);

            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }

        /// <summary>Promote any staged temp draft images to permanent (IPFS) storage, replacing the
        /// campaign's image urls in order. Images already permanent are left untouched. A pin failure
        /// for one image is logged and that image keeps its temp url (the campaign is already on-chain).</summary>
        private async Task PromoteDraftImagesAsync(Domain.Entities.Campaign campaign, CancellationToken ct)
        {
            var current = campaign.Images.Select(i => i.Url).ToList();
            if (current.Count == 0) return;

            var promoted = new List<string>(current.Count);
            var changed = false;

            foreach (var url in current)
            {
                if (!_temp.IsTemp(url)) { promoted.Add(url); continue; }
                try
                {
                    await using var stream = await _temp.OpenReadAsync(url, ct);
                    if (stream is null) { promoted.Add(url); continue; } // file gone — keep the url

                    var fileName = url[(url.LastIndexOf('/') + 1)..];
                    var result = await _permanent.SaveAsync(stream, fileName, ContentTypeOf(fileName), ct);
                    promoted.Add(result.Url);
                    changed = true;
                    await _temp.DeleteAsync(url, ct); // staged copy no longer needed
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Promoting draft image {Url} to permanent storage failed; keeping temp url.", url);
                    promoted.Add(url);
                }
            }

            if (changed) campaign.ReplaceImages(promoted);
        }

        private static string ContentTypeOf(string fileName) =>
            Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                _ => "image/jpeg",
            };
    }
}
