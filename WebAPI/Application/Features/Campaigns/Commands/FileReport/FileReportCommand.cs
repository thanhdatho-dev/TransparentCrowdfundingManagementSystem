using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Campaigns.Commands.FileReport
{
    /// <summary>File a report against a campaign (caller must be an on-chain donor). [offchain, auth, donor, 1e]</summary>
    public record FileReportCommand(
        string Address, string ReporterWallet, string Reason,
        IReadOnlyList<string>? Documents = null) : IRequest<ReportDto>;
}
