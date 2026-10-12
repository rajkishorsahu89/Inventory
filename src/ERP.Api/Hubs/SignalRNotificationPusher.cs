using ERP.Platform.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace ERP.Api.Hubs;

public class SignalRNotificationPusher : INotificationPusher
{
    private readonly IHubContext<NotificationsHub> _hub;

    public SignalRNotificationPusher(IHubContext<NotificationsHub> hub) => _hub = hub;

    public Task PushAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken)
        => _hub.Clients.Group($"user:{userId}").SendAsync("NewNotification", notification, cancellationToken);
}
