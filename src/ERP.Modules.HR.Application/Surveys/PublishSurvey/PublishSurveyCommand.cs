using MediatR;

namespace ERP.Modules.HR.Application.Surveys.PublishSurvey;

public record PublishSurveyCommand(Guid SurveyId) : IRequest;
