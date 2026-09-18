namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public interface IInterviewReadService
{
    Task<IReadOnlyList<InterviewDto>> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken);
}
