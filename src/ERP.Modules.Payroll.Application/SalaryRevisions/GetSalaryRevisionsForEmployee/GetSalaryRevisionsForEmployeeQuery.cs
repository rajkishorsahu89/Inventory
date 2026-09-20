using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevisionsForEmployee;

public record GetSalaryRevisionsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<SalaryRevisionRequestDto>>;
