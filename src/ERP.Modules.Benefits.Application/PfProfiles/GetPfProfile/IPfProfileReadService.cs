namespace ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;

public interface IPfProfileReadService
{
    Task<PfProfileDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PfProfileDto>> GetAll(CancellationToken cancellationToken);
}
