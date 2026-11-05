using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.SalaryStructures;

public class SalaryStructure : Entity
{
    public Guid EmployeeId { get; private set; }
    public decimal Basic { get; private set; }
    public decimal Hra { get; private set; }
    public decimal SpecialAllowance { get; private set; }

    // Optional allowances — zero by default, configured per employee
    public decimal LtaAllowance { get; private set; }
    public decimal MobileAllowance { get; private set; }
    public decimal PetrolAllowance { get; private set; }
    public decimal DriverAllowance { get; private set; }
    public decimal ProfessionalImprovementAllowance { get; private set; }
    public decimal InternetAllowance { get; private set; }
    public decimal MealAllowance { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    // Configurable PF contribution rate (%). Common values: 12 (statutory), 10 (certain
    // industries), 0 (PF-exempt employees). Applies to both employer and employee sides.
    public decimal EmployerPfRatePct { get; private set; } = 12m;

    // Employer NPS contribution as % of Basic. Deductible under Section 80CCD(2) under
    // both Old and New regime (capped at 10% of Basic in the tax calculation). 0 = no NPS.
    public decimal NpsEmployerContributionPct { get; private set; } = 0m;

    public decimal Gross => Basic + Hra + SpecialAllowance
        + LtaAllowance + MobileAllowance + PetrolAllowance + DriverAllowance
        + ProfessionalImprovementAllowance + InternetAllowance + MealAllowance;

    private const decimal PfWageCeiling = 15_000m;
    public decimal EmployerPfContribution => Math.Round(Math.Min(Basic, PfWageCeiling) * (EmployerPfRatePct / 100m), 2);
    public decimal NpsEmployerContribution => Math.Round(Basic * (NpsEmployerContributionPct / 100m), 2);

    public decimal CostToCompany => Gross + EmployerPfContribution + NpsEmployerContribution;

    private SalaryStructure()
    {
        // EF Core
    }

    public static SalaryStructure Create(
        Guid tenantId,
        Guid employeeId,
        decimal basic,
        decimal hra,
        decimal specialAllowance,
        DateOnly effectiveFrom,
        decimal ltaAllowance = 0,
        decimal mobileAllowance = 0,
        decimal petrolAllowance = 0,
        decimal driverAllowance = 0,
        decimal professionalImprovementAllowance = 0,
        decimal internetAllowance = 0,
        decimal mealAllowance = 0,
        decimal employerPfRatePct = 12m,
        decimal npsEmployerContributionPct = 0m)
    {
        if (basic <= 0)
            throw new DomainException("Basic salary must be greater than zero.");

        if (hra < 0 || specialAllowance < 0 || ltaAllowance < 0 || mobileAllowance < 0
            || petrolAllowance < 0 || driverAllowance < 0 || professionalImprovementAllowance < 0
            || internetAllowance < 0 || mealAllowance < 0)
            throw new DomainException("Salary components cannot be negative.");

        if (employerPfRatePct is not (0m or 10m or 12m))
            throw new DomainException("PF rate must be 0%, 10%, or 12%.");

        if (npsEmployerContributionPct is < 0 or > 14)
            throw new DomainException("NPS employer contribution must be between 0% and 14%.");

        return new SalaryStructure
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Basic = basic,
            Hra = hra,
            SpecialAllowance = specialAllowance,
            LtaAllowance = ltaAllowance,
            MobileAllowance = mobileAllowance,
            PetrolAllowance = petrolAllowance,
            DriverAllowance = driverAllowance,
            ProfessionalImprovementAllowance = professionalImprovementAllowance,
            InternetAllowance = internetAllowance,
            MealAllowance = mealAllowance,
            EffectiveFrom = effectiveFrom,
            EmployerPfRatePct = employerPfRatePct,
            NpsEmployerContributionPct = npsEmployerContributionPct
        };
    }
}
