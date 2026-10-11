namespace ERP.Platform.Organisations;

public record OrganisationAiSettingsDto(bool AiEnabled, IReadOnlyList<string> EnabledModules);

public interface IOrganisationAiSettingsService
{
    Task<OrganisationAiSettingsDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task Update(Guid organisationId, bool aiEnabled, IReadOnlyList<string>? enabledModules, CancellationToken cancellationToken);
}
