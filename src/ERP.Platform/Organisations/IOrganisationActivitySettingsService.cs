namespace ERP.Platform.Organisations;

public record OrganisationActivitySettingsDto(bool ActivityMonitoringEnabled, bool ActivityWatchSyncEnabled);

public interface IOrganisationActivitySettingsService
{
    Task<OrganisationActivitySettingsDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task Update(Guid organisationId, bool activityMonitoringEnabled, bool activityWatchSyncEnabled, CancellationToken cancellationToken);
}
