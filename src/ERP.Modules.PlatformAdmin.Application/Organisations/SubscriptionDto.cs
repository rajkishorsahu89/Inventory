namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public record SubscriptionDto(string OrgName, string PlanCode, string Status, DateTime StartDate, DateTime? TrialEndsAt, DateTime? ConvertedAt);
