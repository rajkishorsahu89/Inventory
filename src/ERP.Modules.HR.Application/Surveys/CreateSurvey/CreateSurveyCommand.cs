using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CreateSurvey;

public record CreateSurveyCommand(string Title, string? Description) : IRequest<Guid>;
