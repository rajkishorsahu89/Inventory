namespace ERP.Modules.Tax.Application.TaxProofDocuments;

public interface ITaxProofDocumentReadService
{
    Task<IReadOnlyList<TaxProofDocumentDto>> GetForEmployee(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
    Task<(byte[] Content, string ContentType, string FileName)?> Download(Guid documentId, CancellationToken cancellationToken);
}
