using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetPublishAllowance
{
    /// <summary>Whether the platform is approved for the 5% publish fee on the target chain.
    /// [onchain-read, auth, creator-owns, 2b]</summary>
    public record GetPublishAllowanceQuery(Guid DraftId, string CreatorWallet, int ChainId) : IRequest<AllowanceDto>;
}
