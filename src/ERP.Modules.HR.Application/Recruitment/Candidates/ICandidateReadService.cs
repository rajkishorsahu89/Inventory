namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public interface ICandidateReadService
{
    Task<IReadOnlyList<CandidateDto>> GetAll(CancellationToken cancellationToken);
}
