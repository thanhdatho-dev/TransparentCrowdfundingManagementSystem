using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignAllowance
{
    /// <summary>Whether the donor needs an approve step before donating to this campaign. [onchain-read, 1d]</summary>
    public record GetCampaignAllowanceQuery(string Address, string Donor, string? Amount) : IRequest<AllowanceDto>;
}
