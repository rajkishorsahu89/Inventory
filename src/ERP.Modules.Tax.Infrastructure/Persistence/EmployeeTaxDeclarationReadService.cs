using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class EmployeeTaxDeclarationReadService : IEmployeeTaxDeclarationReadService
{
    private readonly TaxDbContext _db;

    public EmployeeTaxDeclarationReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<EmployeeTaxDeclarationDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .Where(d => d.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<EmployeeTaxDeclarationDto?> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .Where(d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeTaxDeclarationDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .Where(d => d.Status == TaxDeclarationStatus.Submitted)
                .OrderBy(d => d.SubmittedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeTaxDeclarationDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .OrderByDescending(d => d.SubmittedAt))
            .ToListAsync(cancellationToken);

    // Selects the 6 raw itemized fields, not the computed Section80CAmount property
    // — that property is only safe to read on an already-materialized entity (see
    // its own doc comment); EmployeeTaxDeclarationDto computes its own capped total
    // from these raw fields after the query has already run.
    private static IQueryable<EmployeeTaxDeclarationDto> Project(IQueryable<EmployeeTaxDeclaration> query)
        => query.Select(d => new EmployeeTaxDeclarationDto(
            d.Id, d.EmployeeId, d.FinancialYearStartYear, d.RentPaidAnnual, d.IsMetroCity,
            d.PpfAmount, d.ElssAmount, d.LifeInsurancePremiumAmount, d.HomeLoanPrincipalAmount, d.TuitionFeesAmount, d.OtherSection80CAmount,
            d.Section80DSelfAndFamily, d.Section80DParents, d.Regime.ToString(),
            d.Status.ToString(), d.SubmittedAt, d.RejectionReason,
            d.HomeLoanInterestAmount, d.NpsContributionAmount, d.EducationLoanInterestAmount, d.Donation80GAmount));
}
