using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class GetInterviewsForApplicationQueryHandler : IRequestHandler<GetInterviewsForApplicationQuery, IReadOnlyList<InterviewDto>>
{
    private readonly IInterviewReadService _interviewReadService;

    public GetInterviewsForApplicationQueryHandler(IInterviewReadService interviewReadService)
    {
        _interviewReadService = interviewReadService;
    }

    public Task<IReadOnlyList<InterviewDto>> Handle(GetInterviewsForApplicationQuery request, CancellationToken cancellationToken)
        => _interviewReadService.GetForApplication(request.JobApplicationId, cancellationToken);
}
