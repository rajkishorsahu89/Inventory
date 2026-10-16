using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Benefits.Domain.PfProfiles;

// §2.3: statutory rules as configurable, effective-dated data rather than hardcoded
// payroll constants — rates change periodically, and a profile has a real lifecycle
// (an employee can opt in/out, PF applicability can change).
public class EmployeePfProfile : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Uan { get; private set; } = null!;
    public bool PfApplicable { get; private set; }
    public bool PensionApplicable { get; private set; }
    public decimal VoluntaryPfPercentage { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    private EmployeePfProfile()
    {
        // EF Core
    }

    public static EmployeePfProfile Enrol(
        Guid tenantId,
        Guid employeeId,
        string uan,
        bool pensionApplicable,
        decimal voluntaryPfPercentage,
        DateOnly effectiveFrom)
    {
        if (string.IsNullOrWhiteSpace(uan))
            throw new DomainException("UAN is required to enrol an employee in PF.");

        if (voluntaryPfPercentage is < 0 or > 100)
            throw new DomainException("Voluntary PF percentage must be between 0 and 100.");

        return new EmployeePfProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Uan = uan,
            PfApplicable = true,
            PensionApplicable = pensionApplicable,
            VoluntaryPfPercentage = voluntaryPfPercentage,
            EffectiveFrom = effectiveFrom
        };
    }

    public void Update(string uan, bool pensionApplicable, decimal voluntaryPfPercentage)
    {
        if (string.IsNullOrWhiteSpace(uan))
            throw new DomainException("UAN is required.");

        if (voluntaryPfPercentage is < 0 or > 100)
            throw new DomainException("Voluntary PF percentage must be between 0 and 100.");

        Uan = uan;
        PensionApplicable = pensionApplicable;
        VoluntaryPfPercentage = voluntaryPfPercentage;
    }

    public void OptOut(DateOnly effectiveTo)
    {
        if (!PfApplicable)
            throw new DomainException("Employee is already opted out of PF.");

        PfApplicable = false;
        EffectiveTo = effectiveTo;
    }
}
