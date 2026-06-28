using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Campaigns.Commands.SubmitAppeal
{
    /// <summary>Submit an appeal for a reported campaign (stops the 24h auto-suspend). [offchain, auth, creator-owns, 3d]</summary>
    public record SubmitAppealCommand(
        string Address, string CreatorWallet, string Content,
        IReadOnlyList<string>? Documents = null) : IRequest<AppealDto>;
}
