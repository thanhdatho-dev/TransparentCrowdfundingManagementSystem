using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PreparePublish
{
    /// <summary>Build approve(platform 5% fee)+publishCampaign once status=VERIFIED. [tx-prepare, auth, creator-owns, 2b]
    /// <paramref name="ChainId"/> is the network the creator is publishing to (the campaign isn't linked yet,
    /// so it comes from the connected wallet, not the campaign record).</summary>
    public record PreparePublishCommand(Guid DraftId, string CreatorWallet, int ChainId) : IRequest<PreparedTxResultDto>;
}
