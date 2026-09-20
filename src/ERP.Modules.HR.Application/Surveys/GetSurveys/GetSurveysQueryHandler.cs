using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetSurveys;

public class GetSurveysQueryHandler : IRequestHandler<GetSurveysQuery, IReadOnlyList<SurveyDto>>
{
    private readonly ISurveyReadService _readService;

    public GetSurveysQueryHandler(ISurveyReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<SurveyDto>> Handle(GetSurveysQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
