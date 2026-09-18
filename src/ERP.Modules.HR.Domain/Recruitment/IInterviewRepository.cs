namespace ERP.Modules.HR.Domain.Recruitment;

public interface IInterviewRepository
{
    Task<Interview?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Interview interview, CancellationToken cancellationToken);
}
