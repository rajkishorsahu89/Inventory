using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Application.GratuityCalculation;

namespace ERP.Modules.Benefits.Infrastructure;

// India-only for v1, same reasoning as PfCalculationService/EsiCalculationService —
// these are the real Payment of Gratuity Act, 1972 figures (Sec 4: 15 days' wages
// per completed year of service, wages = last drawn Basic; Sec 4(3): the
// ₹20,00,000 statutory ceiling), not a placeholder, but named constants here
// rather than configurable data — periodically revised by government
// notification, generalizing to a country-agnostic StatutoryRuleSet is the
// documented next step once a second country is an actual requirement, not
// before.
//
// This codebase has no Dearness Allowance field anywhere (SalaryStructure only
// has Basic/Hra/SpecialAllowance), so the Act's "Basic + DA" wage figure
// collapses to just Basic here — flagged the same way EsiCalculationService
// flags its own known simplification: needs CA review before relying on it.
public class GratuityCalculationService : IGratuityCalculationService
{
    private const int MinimumYearsOfService = 5;
    private const decimal DaysPerCompletedYear = 15m;
    private const decimal DaysPerMonth = 26m;
    private const decimal StatutoryCeiling = 2000000m;

    public Task<GratuityResult> Calculate(decimal lastDrawnBasic, DateOnly dateOfJoining, DateOnly asOfDate, CancellationToken cancellationToken)
    {
        if (asOfDate <= dateOfJoining)
            throw new DomainException("As-of date must be after the date of joining.");

        var completedYears = CalculateCompletedYears(dateOfJoining, asOfDate);
        var eligible = completedYears >= MinimumYearsOfService;
        var amount = eligible
            ? Math.Min(StatutoryCeiling, Math.Round(lastDrawnBasic * DaysPerCompletedYear / DaysPerMonth * completedYears, 2))
            : 0m;

        return Task.FromResult(new GratuityResult(completedYears, eligible, amount));
    }

    // Explanation to Sec 4(2): a period of service in excess of six months past a
    // completed year counts as one full additional year; six months or less is
    // dropped entirely (not "six months or more" — exactly six months does NOT
    // round up). Compared against the anniversary date plus six months directly
    // (rather than a manual month/day subtraction) so a same-day boundary is
    // exact regardless of varying month lengths.
    internal static int CalculateCompletedYears(DateOnly dateOfJoining, DateOnly asOfDate)
    {
        var years = asOfDate.Year - dateOfJoining.Year;
        var anniversary = dateOfJoining.AddYears(years);

        if (anniversary > asOfDate)
        {
            years--;
            anniversary = dateOfJoining.AddYears(years);
        }

        return asOfDate > anniversary.AddMonths(6) ? years + 1 : years;
    }
}
