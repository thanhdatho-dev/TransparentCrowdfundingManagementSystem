using Application.Common;
using Application.DTOs.CampaignDTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCategories
{
    public class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, IReadOnlyList<CategoryCountDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetCategoriesQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<IReadOnlyList<CategoryCountDto>> Handle(GetCategoriesQuery request, CancellationToken ct)
        {
            var counts = await _uow.Campaigns.ListedCategoryCountsAsync(ct);

            // Always return all five categories, even those with zero campaigns.
            return Enum.GetValues<CampaignCategory>()
                .Select(c => new CategoryCountDto
                {
                    Code = c.Code(),
                    Count = counts.TryGetValue(c, out var n) ? n : 0
                })
                .ToList();
        }
    }
}
