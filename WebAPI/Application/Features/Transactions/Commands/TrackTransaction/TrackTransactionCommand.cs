using MediatR;

namespace Application.Features.Transactions.Commands.TrackTransaction
{
    /// <summary>Register a submitted tx hash for status tracking. [offchain, auth, 1d]</summary>
    public record TrackTransactionCommand(
        string TxHash,
        string Type,
        string FromAddress,
        string? CampaignAddress) : IRequest<Unit>;
}
