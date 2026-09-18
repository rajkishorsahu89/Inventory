using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public record GetInterviewsForApplicationQuery(Guid JobApplicationId) : IRequest<IReadOnlyList<InterviewDto>>;
