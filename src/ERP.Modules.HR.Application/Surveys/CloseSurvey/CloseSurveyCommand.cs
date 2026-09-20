using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CloseSurvey;

public record CloseSurveyCommand(Guid SurveyId) : IRequest;
