using MediatR;

namespace Application.Features.Campaigns.Commands.DeleteDraft
{
    /// <summary>Delete a creator's own off-chain draft (never published). [offchain, auth, creator-owns, 2b]</summary>
    public record DeleteDraftCommand(Guid Id, string CreatorWallet) : IRequest<Unit>;
}
