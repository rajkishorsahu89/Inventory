using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetActiveSurveysForEmployee;

public class GetActiveSurveysForEmployeeQueryHandler : IRequestHandler<GetActiveSurveysForEmployeeQuery, IReadOnlyList<SurveyDto>>
{
    private readonly ISurveyReadService _readService;

    public GetActiveSurveysForEmployeeQueryHandler(ISurveyReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<SurveyDto>> Handle(GetActiveSurveysForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetActiveForEmployee(request.EmployeeId, cancellationToken);
}
