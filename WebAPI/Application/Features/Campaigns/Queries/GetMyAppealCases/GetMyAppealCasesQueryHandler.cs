using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyAppealCases
{
    public class GetMyAppealCasesQueryHandler : IRequestHandler<GetMyAppealCasesQuery, IReadOnlyList<AppealCaseDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetMyAppealCasesQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<IReadOnlyList<AppealCaseDto>> Handle(GetMyAppealCasesQuery request, CancellationToken ct)
        {
            var underAppeal = await _uow.Campaigns.ListByCreatorUnderAppealAsync(request.CreatorWallet, ct);
            var appeals = await _uow.Moderation.ListAppealsByCreatorAsync(request.CreatorWallet, ct);

            // At most one appeal matters per campaign — the latest (a rejected one may be followed by another).
            var latestByCampaign = appeals
                .GroupBy(a => a.CampaignId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.CreatedAt).First());

            var now = DateTime.UtcNow;
            var cases = new Dictionary<Guid, AppealCaseDto>();

            // 1) Campaigns currently in the appeal window — these are the actionable ones.
            foreach (var c in underAppeal)
            {
                latestByCampaign.TryGetValue(c.Id, out var appeal);
                cases[c.Id] = new AppealCaseDto
                {
                    CampaignId = c.Id,
                    CampaignTitle = c.Title,
                    CampaignAddress = c.OnChainAddress,
                    ModerationStatus = c.ModerationStatus.ToString(),
                    AppealDeadline = c.AppealDeadline,
                    // Mirrors SubmitAppeal's guards: in-window, not past deadline, no pending appeal.
                    CanAppeal = (c.AppealDeadline is null || c.AppealDeadline > now)
                                && (appeal is null || appeal.Status != AppealStatus.SUBMITTED),
                    Appeal = appeal?.ToDto()
                };
            }

            // 2) Appeal history whose campaign is no longer UNDER_APPEAL (e.g. accepted → moderation NONE).
            foreach (var (campaignId, appeal) in latestByCampaign)
            {
                if (cases.ContainsKey(campaignId)) continue;
                cases[campaignId] = new AppealCaseDto
                {
                    CampaignId = campaignId,
                    CampaignTitle = appeal.Campaign?.Title ?? string.Empty,
                    CampaignAddress = appeal.Campaign?.OnChainAddress,
                    ModerationStatus = appeal.Campaign?.ModerationStatus.ToString() ?? CampaignModerationStatus.NONE.ToString(),
                    AppealDeadline = appeal.Campaign?.AppealDeadline,
                    CanAppeal = false,
                    Appeal = appeal.ToDto()
                };
            }

            // Actionable first, then most recent activity.
            return cases.Values
                .OrderByDescending(x => x.CanAppeal)
                .ThenByDescending(x => x.Appeal?.CreatedAt ?? x.AppealDeadline ?? DateTime.MinValue)
                .ToList();
        }
    }
}
