using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetSurveyResults;

public class GetSurveyResultsQueryHandler : IRequestHandler<GetSurveyResultsQuery, SurveyResultsDto?>
{
    private readonly ISurveyReadService _readService;

    public GetSurveyResultsQueryHandler(ISurveyReadService readService)
    {
        _readService = readService;
    }

    public Task<SurveyResultsDto?> Handle(GetSurveyResultsQuery request, CancellationToken cancellationToken)
        => _readService.GetResults(request.SurveyId, cancellationToken);
}
