using ERP.Modules.Benefits.Application.PfCalculation;
using ERP.Modules.Benefits.Domain.PfProfiles;
using ERP.Modules.Benefits.Infrastructure.Persistence;

namespace ERP.Modules.Benefits.Infrastructure;

// India-only for v1, per §2.3's resolved decision — these percentages are the real
// EPF Scheme 1952 / EPS 1995 rates, not a placeholder, but they're named constants
// here rather than configurable data. Generalizing to a country-agnostic
// StatutoryRuleSet (effective-dated, configurable rates) is the documented next step
// once a second country is an actual requirement — not before.
public class PfCalculationService : IPfCalculationService
{
    private const decimal PfWageCeiling = 15000m;
    private const decimal EmployeeContributionRate = 0.12m;
    private const decimal EmployerEpsRate = 0.0833m;
    private const decimal EmployerTotalRate = 0.12m;

    // EDLI (Employee Deposit Linked Insurance) — employer-only, 0.5% of the same
    // capped PF wage. Added for PF ECR, which requires the figure as its own column;
    // has no NetPay impact, same as PensionContribution/PfEmployerContribution.
    private const decimal EdliRate = 0.005m;

    private readonly IEmployeePfProfileRepository _repository;

    public PfCalculationService(IEmployeePfProfileRepository repository)
    {
        _repository = repository;
    }

    public async Task<PfCalculationResult> Calculate(Guid employeeId, decimal basicWage, CancellationToken cancellationToken, decimal pfRatePct = 12m)
    {
        // Salary structure says PF exempt — skip profile lookup entirely
        if (pfRatePct == 0m)
            return new PfCalculationResult(0, 0, 0, 0, 0);

        var profile = await _repository.GetActiveByEmployeeId(employeeId, cancellationToken);
        if (profile is null || !profile.PfApplicable)
            return new PfCalculationResult(0, 0, 0, 0, 0);

        var pfWage = Math.Min(basicWage, PfWageCeiling);
        var rate = pfRatePct / 100m;

        var employeeContribution = Math.Round(pfWage * rate, 2);
        if (profile.VoluntaryPfPercentage > 0)
            employeeContribution += Math.Round(basicWage * (profile.VoluntaryPfPercentage / 100m), 2);

        decimal pensionContribution = 0;
        decimal employerContribution;

        // EPS rate is always 8.33% regardless of whether the total rate is 10% or 12%
        if (profile.PensionApplicable)
        {
            pensionContribution = Math.Round(pfWage * EmployerEpsRate, 2);
            employerContribution = Math.Round(pfWage * rate, 2) - pensionContribution;
        }
        else
        {
            employerContribution = Math.Round(pfWage * rate, 2);
        }

        var edliContribution = Math.Round(pfWage * EdliRate, 2);

        return new PfCalculationResult(pfWage, employeeContribution, employerContribution, pensionContribution, edliContribution);
    }
}
