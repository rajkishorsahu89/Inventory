using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RequestSalaryRevision;

public record RequestSalaryRevisionCommand(
    Guid EmployeeId,
    decimal ProposedBasic,
    decimal ProposedHra,
    decimal ProposedSpecialAllowance,
    DateOnly EffectiveFrom,
    string Reason) : IRequest<Guid>;
