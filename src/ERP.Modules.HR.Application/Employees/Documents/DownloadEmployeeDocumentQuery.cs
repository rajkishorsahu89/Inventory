using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public record DownloadEmployeeDocumentQuery(Guid EmployeeId, Guid DocumentId) : IRequest<EmployeeDocumentDownload?>;

public record EmployeeDocumentDownload(Stream Content, string FileName, string ContentType);
