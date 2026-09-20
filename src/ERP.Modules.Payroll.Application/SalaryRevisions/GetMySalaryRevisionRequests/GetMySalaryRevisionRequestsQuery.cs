using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetMySalaryRevisionRequests;

public record GetMySalaryRevisionRequestsQuery : IRequest<IReadOnlyList<SalaryRevisionRequestDto>>;
