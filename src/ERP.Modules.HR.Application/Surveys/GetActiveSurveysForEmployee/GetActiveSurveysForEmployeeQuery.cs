using MediatR;

namespace ERP.Modules.HR.Application.Surveys.GetActiveSurveysForEmployee;

public record GetActiveSurveysForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<SurveyDto>>;
