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
            var underAppeal = await _uow.Campaigns.ListByCreatorAppealableAsync(request.CreatorWallet, ct);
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
                    // Mirrors SubmitAppeal's guards: appealable state, no pending appeal. The deadline
                    // only gates the UNDER_APPEAL window; once SUSPENDED the creator may contest anytime.
                    CanAppeal = (c.ModerationStatus == CampaignModerationStatus.SUSPENDED
                                 || c.AppealDeadline is null || c.AppealDeadline > now)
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

            // Attach the donor reports that triggered moderation so the creator can see — and rebut —
            // the accusations. Reporter identity is stripped by ToReasonDto.
            //
            // A campaign may go through several moderation cycles. Surface ONLY the current cycle's
            // reports — those filed AFTER the most recently resolved (ACCEPTED/REJECTED) prior appeal
            // — so the creator isn't re-shown old accusations already dealt with last time. With no
            // prior resolved appeal, every report belongs to this first cycle.
            var priorResolvedAt = appeals
                .Where(a => a.Status is AppealStatus.ACCEPTED or AppealStatus.REJECTED)
                .GroupBy(a => a.CampaignId)
                .ToDictionary(g => g.Key, g => g.Max(a => a.CreatedAt));

            var reportsByCampaign = (await _uow.Moderation.ListReportsByCampaignsAsync(cases.Keys.ToList(), ct))
                .GroupBy(r => r.CampaignId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (campaignId, dto) in cases)
            {
                if (!reportsByCampaign.TryGetValue(campaignId, out var reports)) continue;
                var cutoff = priorResolvedAt.TryGetValue(campaignId, out var t) ? t : (DateTime?)null;
                dto.Reports = reports
                    .Where(r => cutoff is null || r.CreatedAt > cutoff)
                    .Select(r => r.ToReasonDto())
                    .ToList();
            }

            // Actionable first, then most recent activity.
            return cases.Values
                .OrderByDescending(x => x.CanAppeal)
                .ThenByDescending(x => x.Appeal?.CreatedAt ?? x.AppealDeadline ?? DateTime.MinValue)
                .ToList();
        }
    }
}
