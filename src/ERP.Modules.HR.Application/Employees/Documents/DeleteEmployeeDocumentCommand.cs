using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public record DeleteEmployeeDocumentCommand(Guid EmployeeId, Guid DocumentId) : IRequest;
