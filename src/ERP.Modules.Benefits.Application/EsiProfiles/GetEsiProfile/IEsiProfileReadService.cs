namespace ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;

public interface IEsiProfileReadService
{
    Task<EsiProfileDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EsiProfileDto>> GetAll(CancellationToken cancellationToken);
}
