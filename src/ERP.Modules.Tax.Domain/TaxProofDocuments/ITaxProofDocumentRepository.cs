namespace ERP.Modules.Tax.Domain.TaxProofDocuments;

public interface ITaxProofDocumentRepository
{
    Task<TaxProofDocument?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(TaxProofDocument document, CancellationToken cancellationToken);
    void Remove(TaxProofDocument document);
}
