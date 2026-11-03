using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class TaxProofDocumentRepository : ITaxProofDocumentRepository
{
    private readonly TaxDbContext _db;

    public TaxProofDocumentRepository(TaxDbContext db) => _db = db;

    public Task<TaxProofDocument?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.TaxProofDocuments.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task Add(TaxProofDocument document, CancellationToken cancellationToken)
    {
        _db.TaxProofDocuments.Add(document);
        return Task.CompletedTask;
    }

    public void Remove(TaxProofDocument document)
        => _db.TaxProofDocuments.Remove(document);
}
