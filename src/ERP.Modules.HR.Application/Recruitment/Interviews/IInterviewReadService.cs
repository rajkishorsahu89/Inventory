using ERP.Modules.HR.Application.Recruitment.CandidatePortal;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public interface IInterviewReadService
{
    Task<IReadOnlyList<InterviewDto>> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CandidateInterviewDto>> GetForApplicationCandidateView(Guid applicationId, Guid candidateId, CancellationToken cancellationToken);
}
