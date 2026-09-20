using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.ApproveSalaryRevision;

public record ApproveSalaryRevisionCommand(Guid RequestId) : IRequest;
