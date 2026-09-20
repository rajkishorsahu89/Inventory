using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetPendingSalaryRevisions;

public record GetPendingSalaryRevisionsQuery : IRequest<IReadOnlyList<SalaryRevisionRequestDto>>;
