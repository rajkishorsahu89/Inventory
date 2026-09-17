namespace ERP.Modules.Benefits.Application.GratuityCalculation;

// The stable public contract other modules (Payroll) depend on — same seam as
// IPfCalculationService/IEsiCalculationService. Unlike those, there's no profile
// to look up: gratuity coverage under the Payment of Gratuity Act, 1972 is
// automatic and universal past 5 years of service, with no opt-in/opt-out or
// enrollment number — so this is a pure calculation with no repository
// dependency at all.
public interface IGratuityCalculationService
{
    Task<GratuityResult> Calculate(decimal lastDrawnBasic, DateOnly dateOfJoining, DateOnly asOfDate, CancellationToken cancellationToken);
}
