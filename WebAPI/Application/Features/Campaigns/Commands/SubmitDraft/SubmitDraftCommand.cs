using MediatR;

namespace Application.Features.Campaigns.Commands.SubmitDraft
{
    /// <summary>Submit a draft for admin review → PENDING. [offchain, auth, wallet, email, creator-owns, 2b]</summary>
    public record SubmitDraftCommand(Guid Id, string CreatorWallet) : IRequest<Unit>;
}
