using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RejectSalaryRevision;

public record RejectSalaryRevisionCommand(Guid RequestId, string RejectionReason) : IRequest;
