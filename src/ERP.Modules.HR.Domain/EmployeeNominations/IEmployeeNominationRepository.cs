namespace ERP.Modules.HR.Domain.EmployeeNominations;

public interface IEmployeeNominationRepository
{
    Task Add(EmployeeNomination nomination, CancellationToken cancellationToken);
    Task<EmployeeNomination?> GetById(Guid id, CancellationToken cancellationToken);
    Task Delete(EmployeeNomination nomination, CancellationToken cancellationToken);
}
