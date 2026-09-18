using ERP.Modules.HR.Application.Employees.Documents;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeDocumentReadService : IEmployeeDocumentReadService
{
    private readonly HrDbContext _db;

    public EmployeeDocumentReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeDocumentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.EmployeeDocuments
            .AsNoTracking()
            .Where(d => d.EmployeeId == employeeId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new EmployeeDocumentDto(
                d.Id, d.FileName, d.ContentType, d.SizeBytes, d.Category.ToString(), d.UploadedAt,
                d.RequiresSignature, d.SignedAt, d.SignatureName))
            .ToListAsync(cancellationToken);
}
