using MediatR;

namespace Application.Features.Admin.Commands.OpenAppeal
{
    /// <summary>Notify the creator of a report and start the 24h appeal timer → UNDER_APPEAL. [offchain, admin, 3d]</summary>
    public record OpenAppealCommand(string Address, string AdminId) : IRequest<Unit>;
}
