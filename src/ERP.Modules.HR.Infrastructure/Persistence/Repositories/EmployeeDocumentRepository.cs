using ERP.Modules.HR.Domain.Employees.Documents;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeDocumentRepository : IEmployeeDocumentRepository
{
    private readonly HrDbContext _db;

    public EmployeeDocumentRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(EmployeeDocument document, CancellationToken cancellationToken)
    {
        _db.EmployeeDocuments.Add(document);
        return Task.CompletedTask;
    }

    public Task<EmployeeDocument?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeDocuments.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task Remove(EmployeeDocument document, CancellationToken cancellationToken)
    {
        _db.EmployeeDocuments.Remove(document);
        return Task.CompletedTask;
    }
}
