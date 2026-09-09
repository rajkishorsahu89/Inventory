namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public record SubscriptionDto(string PlanCode, string Status, DateTime StartDate, DateTime? TrialEndsAt, DateTime? ConvertedAt);
