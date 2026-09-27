using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Surveys;

// Lets ERP.Platform.Notifications alert the survey's audience without HR
// knowing Users/notifications exist — same shape as EmployeeInvitedEvent.
// RecipientUserIds is fully resolved here (by PublishSurveyCommandHandler,
// via IEmployeeRepository) rather than carrying DepartmentId/BranchId for the
// handler to re-resolve itself: Platform has no access to HR's
// Infrastructure/DbContext (see ERP.Platform.csproj's comment), so the
// audience query has to happen on the HR side before this is raised.
public record SurveyPublishedEvent(Guid TenantId, Guid SurveyId, string Title, IReadOnlyList<Guid> RecipientUserIds) : IDomainEvent;
