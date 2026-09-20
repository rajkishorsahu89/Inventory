using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetSurveys;

public record GetSurveysQuery : IRequest<IReadOnlyList<SurveyDto>>;
