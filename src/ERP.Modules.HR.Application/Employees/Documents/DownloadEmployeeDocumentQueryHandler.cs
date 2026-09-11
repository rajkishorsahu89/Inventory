using ERP.Modules.HR.Domain.Employees.Documents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class DownloadEmployeeDocumentQueryHandler : IRequestHandler<DownloadEmployeeDocumentQuery, EmployeeDocumentDownload?>
{
    private readonly IEmployeeDocumentRepository _documentRepository;
    private readonly IEmployeeDocumentStorage _storage;

    public DownloadEmployeeDocumentQueryHandler(IEmployeeDocumentRepository documentRepository, IEmployeeDocumentStorage storage)
    {
        _documentRepository = documentRepository;
        _storage = storage;
    }

    public async Task<EmployeeDocumentDownload?> Handle(DownloadEmployeeDocumentQuery request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetById(request.DocumentId, cancellationToken);
        if (document is null || document.EmployeeId != request.EmployeeId)
            return null;

        var content = await _storage.Open(document.StorageKey, cancellationToken);
        return new EmployeeDocumentDownload(content, document.FileName, document.ContentType);
    }
}
