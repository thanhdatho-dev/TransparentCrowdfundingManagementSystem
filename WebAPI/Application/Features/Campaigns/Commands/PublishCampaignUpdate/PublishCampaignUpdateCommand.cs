using Application.DTOs.Notifications;
using MediatR;

namespace Application.Features.Campaigns.Commands.PublishCampaignUpdate
{
    /// <summary>Creator publishes an activity/blog update on their (published) campaign. Notifies donors (#4).</summary>
    public record PublishCampaignUpdateCommand(string Address, string AuthorWallet, string Title, string Body)
        : IRequest<CampaignUpdateDto>;
}
