using ERP.Modules.Benefits.Application.EsiCalculation;
using ERP.Modules.Benefits.Domain.EsiProfiles;

namespace ERP.Modules.Benefits.Infrastructure;

// India-only for v1, same reasoning as PfCalculationService (§2.3): real ESI Act
// 1948 rates, named constants rather than configurable data until a second country
// is an actual requirement.
//
// Eligibility is a simplified "wage <= ceiling this month -> contribute this month"
// check, recomputed every run — not the real "continue contributing to the end of
// the 6-month contribution period" rule (an employee who crosses the ceiling
// mid-period should, by law, keep contributing until that period ends). That
// nuance is deliberately not modeled; flagged here and in the compliance-exports
// plan's "Explicitly Deferred" section, needs CA review before relying on it.
public class EsiCalculationService : IEsiCalculationService
{
    private const decimal EsiWageCeiling = 21000m;
    private const decimal EmployeeRate = 0.0075m;
    private const decimal EmployerRate = 0.0325m;

    private readonly IEmployeeEsiProfileRepository _repository;

    public EsiCalculationService(IEmployeeEsiProfileRepository repository)
    {
        _repository = repository;
    }

    public async Task<EsiCalculationResult> Calculate(Guid employeeId, decimal grossWage, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetActiveByEmployeeId(employeeId, cancellationToken);

        // Unlike PF's wage ceiling (which only caps the contribution *base*, so
        // contributions always apply), ESI's ceiling zeroes the contribution
        // entirely above it — that is real ESI law, not a simplification.
        if (profile is null || !profile.EsiApplicable || grossWage > EsiWageCeiling)
            return new EsiCalculationResult(0, 0, 0);

        var employeeContribution = Math.Round(grossWage * EmployeeRate, 2);
        var employerContribution = Math.Round(grossWage * EmployerRate, 2);

        return new EsiCalculationResult(grossWage, employeeContribution, employerContribution);
    }
}
