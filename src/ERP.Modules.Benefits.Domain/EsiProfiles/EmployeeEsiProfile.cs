using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Benefits.Domain.EsiProfiles;

// Mirrors EmployeePfProfile's shape almost exactly (§2.3: statutory rules as
// configurable, effective-dated data). EsiApplicable means "in scope for the ESI
// scheme at all" (an admin toggle) — month-to-month eligibility by the ₹21,000 wage
// ceiling is evaluated fresh every payroll run in EsiCalculationService, not stored
// here, exactly how PfCalculationService already treats its own ₹15,000 ceiling as
// a per-run cap with no historical lock-in. The real "continue contributing to the
// end of the 6-month contribution period after crossing the ceiling mid-period" ESI
// rule is deliberately not modeled — flagged here, needs CA review before relying
// on it for actual filing.
public class EmployeeEsiProfile : Entity
{
    public Guid EmployeeId { get; private set; }
    public string EsiNumber { get; private set; } = null!;
    public bool EsiApplicable { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    private EmployeeEsiProfile()
    {
        // EF Core
    }

    public static EmployeeEsiProfile Enrol(Guid tenantId, Guid employeeId, string esiNumber, DateOnly effectiveFrom)
    {
        if (string.IsNullOrWhiteSpace(esiNumber))
            throw new DomainException("ESI number is required to enrol an employee in ESI.");

        return new EmployeeEsiProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            EsiNumber = esiNumber,
            EsiApplicable = true,
            EffectiveFrom = effectiveFrom
        };
    }

    public void Update(string esiNumber)
    {
        if (string.IsNullOrWhiteSpace(esiNumber))
            throw new DomainException("ESI number is required.");

        EsiNumber = esiNumber;
    }

    public void OptOut(DateOnly effectiveTo)
    {
        if (!EsiApplicable)
            throw new DomainException("Employee is already opted out of ESI.");

        EsiApplicable = false;
        EffectiveTo = effectiveTo;
    }
}
