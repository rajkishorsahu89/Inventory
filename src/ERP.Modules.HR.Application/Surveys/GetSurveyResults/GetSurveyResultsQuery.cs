using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetSurveyResults;

public record GetSurveyResultsQuery(Guid SurveyId) : IRequest<SurveyResultsDto?>;
