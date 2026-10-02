namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public record OrganisationSummaryDto(Guid Id, string Name, DateTime CreatedAt, int ActiveModuleCount, string? SubscriptionStatus);
