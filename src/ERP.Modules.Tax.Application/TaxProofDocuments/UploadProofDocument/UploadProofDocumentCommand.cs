using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.UploadProofDocument;

public record UploadProofDocumentCommand(
    Guid EmployeeId,
    int FinancialYearStartYear,
    string Category,
    string FileName,
    string ContentType,
    byte[] Content,
    Guid UploadedByUserId,
    int? Month = null,
    int? Year = null,
    string? ReferenceNumber = null) : IRequest<Guid>;
