using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public record SignEmployeeDocumentCommand(Guid EmployeeId, Guid DocumentId, string SignatureName) : IRequest;
