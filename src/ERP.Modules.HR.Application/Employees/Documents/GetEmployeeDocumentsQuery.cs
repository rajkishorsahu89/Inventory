using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public record GetEmployeeDocumentsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeDocumentDto>>;
