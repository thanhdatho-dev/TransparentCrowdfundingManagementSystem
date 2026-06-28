using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyAppealCases
{
    /// <summary>Campaigns the creator may appeal (UNDER_APPEAL) plus their appeal history,
    /// for the creator's appeal page. [offchain, auth, creator, 3d]</summary>
    public record GetMyAppealCasesQuery(string CreatorWallet) : IRequest<IReadOnlyList<AppealCaseDto>>;
}
