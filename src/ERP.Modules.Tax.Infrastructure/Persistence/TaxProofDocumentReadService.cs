using ERP.Modules.Tax.Application.TaxProofDocuments;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class TaxProofDocumentReadService : ITaxProofDocumentReadService
{
    private readonly TaxDbContext _db;

    public TaxProofDocumentReadService(TaxDbContext db) => _db = db;

    public async Task<IReadOnlyList<TaxProofDocumentDto>> GetForEmployee(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.TaxProofDocuments.AsNoTracking()
            .Where(d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear)
            .OrderBy(d => d.UploadedAt)
            .Select(d => new TaxProofDocumentDto(d.Id, d.EmployeeId, d.FinancialYearStartYear, d.Category, d.FileName, d.ContentType, d.SizeBytes, d.UploadedAt, d.Month, d.Year, d.ReferenceNumber, d.ReviewStatus.ToString(), d.ReviewedAt, d.RejectionNote))
            .ToListAsync(cancellationToken);

    public async Task<(byte[] Content, string ContentType, string FileName)?> Download(Guid documentId, CancellationToken cancellationToken)
    {
        var doc = await _db.TaxProofDocuments.AsNoTracking()
            .Where(d => d.Id == documentId)
            .Select(d => new { d.FileContent, d.ContentType, d.FileName })
            .FirstOrDefaultAsync(cancellationToken);
        if (doc is null) return null;
        return (doc.FileContent, doc.ContentType, doc.FileName);
    }
}
