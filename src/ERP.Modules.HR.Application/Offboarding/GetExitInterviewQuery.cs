using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record GetExitInterviewQuery(Guid EmployeeId) : IRequest<ExitInterviewDto?>;
