namespace ERP.Modules.HR.Domain.Recruitment;

public interface ICandidateRepository
{
    Task<Candidate?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Candidate candidate, CancellationToken cancellationToken);
}
