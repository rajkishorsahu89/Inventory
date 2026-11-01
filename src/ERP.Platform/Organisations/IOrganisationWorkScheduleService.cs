namespace ERP.Platform.Organisations;

public record OrganisationWorkScheduleDto(IReadOnlyList<int> WorkingDays);

public interface IOrganisationWorkScheduleService
{
    Task<OrganisationWorkScheduleDto> Get(Guid organisationId, CancellationToken cancellationToken);
    Task Update(Guid organisationId, IReadOnlyList<int> workingDays, CancellationToken cancellationToken);
}
