using ERP.Modules.Tax.Domain.TaxDeclarations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class EmployeeTaxDeclarationRepository : IEmployeeTaxDeclarationRepository
{
    private readonly TaxDbContext _db;

    public EmployeeTaxDeclarationRepository(TaxDbContext db)
    {
        _db = db;
    }

    public Task<EmployeeTaxDeclaration?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeTaxDeclarations.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<EmployeeTaxDeclaration?> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => _db.EmployeeTaxDeclarations.SingleOrDefaultAsync(
            d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear, cancellationToken);

    public Task<EmployeeTaxDeclaration?> GetVerifiedForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => _db.EmployeeTaxDeclarations.SingleOrDefaultAsync(
            d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear
                && d.Status == TaxDeclarationStatus.Verified,
            cancellationToken);

    public Task Add(EmployeeTaxDeclaration declaration, CancellationToken cancellationToken)
    {
        _db.EmployeeTaxDeclarations.Add(declaration);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<EmployeeTaxDeclaration>> GetAllDraftsForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.EmployeeTaxDeclarations
            .Where(d => d.FinancialYearStartYear == financialYearStartYear && d.Status == TaxDeclarationStatus.Draft)
            .ToListAsync(cancellationToken);
}
