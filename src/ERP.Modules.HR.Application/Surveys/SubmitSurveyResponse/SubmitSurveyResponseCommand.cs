using MediatR;

namespace ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;

public record SubmitSurveyResponseCommand(Guid SurveyId, Guid EmployeeId, int Score, string? Comment) : IRequest;
