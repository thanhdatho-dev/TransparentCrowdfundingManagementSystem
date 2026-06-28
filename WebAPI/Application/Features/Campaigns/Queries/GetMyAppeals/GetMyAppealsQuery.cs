using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyAppeals
{
    /// <summary>Appeal requests against the creator's campaigns + deadlines. [offchain, auth, creator, 3d]</summary>
    public record GetMyAppealsQuery(string CreatorWallet) : IRequest<IReadOnlyList<AppealDto>>;
}
