using Domain.Enums;

namespace Application.DTOs.Notifications
{
    /// <summary>The rendered content of a notification, independent of who receives it. Built once by
    /// a caller/handler and fanned out to N recipients by the <c>INotificationService</c>.</summary>
    public sealed record NotificationContent(
        NotificationType Type,
        string Title,
        string Message,
        string? Link = null,
        object? Metadata = null);
}
