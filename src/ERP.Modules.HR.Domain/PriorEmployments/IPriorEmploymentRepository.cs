namespace ERP.Modules.HR.Domain.PriorEmployments;

public interface IPriorEmploymentRepository
{
    Task Add(PriorEmployment entry, CancellationToken cancellationToken);
}
