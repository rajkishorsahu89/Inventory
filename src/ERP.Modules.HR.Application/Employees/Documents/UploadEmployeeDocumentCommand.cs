using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

// Content is a Stream rather than the ASP.NET Core IFormFile type so Application
// stays free of any web-framework dependency — the controller is the one place
// that knows about multipart form uploads.
public record UploadEmployeeDocumentCommand(
    Guid EmployeeId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Category,
    Stream Content,
    bool RequiresSignature = false) : IRequest<Guid>;
