using Application.DTOs.Notifications;
using Domain.Entities;

namespace Application.Mappers
{
    public static class NotificationMappers
    {
        public static NotificationDto ToDto(this Notification n) => new()
        {
            Id = n.Id,
            Type = n.Type.ToString(),
            Title = n.Title,
            Message = n.Message,
            Link = n.Link,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        };

        public static CampaignUpdateDto ToDto(this CampaignUpdate u) => new()
        {
            Id = u.Id,
            CampaignId = u.CampaignId,
            AuthorWallet = u.AuthorWallet,
            Title = u.Title,
            Body = u.Body,
            CreatedAt = u.CreatedAt
        };
    }
}
