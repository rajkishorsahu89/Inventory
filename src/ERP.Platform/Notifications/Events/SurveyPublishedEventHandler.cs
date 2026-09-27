using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Platform.Notifications.Events;

// Mirror of EmployeeInvitedEventHandler: reacts to HR publishing a survey by
// notifying its resolved audience — HR raises the event without knowing
// Users/notifications exist. RecipientUserIds is already fully resolved by
// PublishSurveyCommandHandler (via IEmployeeRepository), so this handler never
// needs to query HR's Employee table itself — see SurveyPublishedEvent's own
// comment for why that split exists.
public class SurveyPublishedEventHandler : INotificationHandler<SurveyPublishedEvent>
{
    private readonly INotificationService _notificationService;

    public SurveyPublishedEventHandler(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task Handle(SurveyPublishedEvent notification, CancellationToken cancellationToken)
    {
        var body = $"\"{notification.Title}\" is open for responses. Your answer is anonymous.";

        foreach (var userId in notification.RecipientUserIds)
        {
            await _notificationService.Create(
                notification.TenantId, userId, "New survey to complete", body, "/my-workspace?tab=surveys",
                NotificationCategory.SurveyPublished, cancellationToken);
        }
    }
}
