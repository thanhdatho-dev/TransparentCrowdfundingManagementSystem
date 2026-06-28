using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCategories
{
    /// <summary>The 5 fixed categories with their live count of publicly listed campaigns. [offchain, 1a]</summary>
    public record GetCategoriesQuery() : IRequest<IReadOnlyList<CategoryCountDto>>;
}
