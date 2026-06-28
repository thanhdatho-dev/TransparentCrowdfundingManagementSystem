using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareDonate
{
    /// <summary>
    /// Pre-validate (state, balance, allowance, decimals) and build the approve(if needed)+donate
    /// unsigned tx payloads. [tx-prepare, auth, wallet, 1d]. <paramref name="Amount"/> is in
    /// 6-decimal base units (string to preserve precision).
    /// </summary>
    public record PrepareDonateCommand(string CampaignAddress, string DonorAddress, string Amount)
        : IRequest<PrepareDonateResultDto>;
}
