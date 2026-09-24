using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevision;

public record GetSalaryRevisionQuery(Guid Id) : IRequest<SalaryRevisionRequestDto?>;
