using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Benefits.Domain.InsurancePlans;

// An admin-defined plan (e.g. "Group Health - Family Floater") employees can
// enrol in — the catalog, not the enrollment itself (see InsuranceEnrollments).
// No payroll deduction wiring yet: MonthlyPremium is recorded for the employee
// to see what a plan costs, not fed into RunPayrollCommandHandler — a real
// deduction pipeline is a bigger, separate piece of work than "let people enrol."
public class InsurancePlan : Entity
{
    public string Name { get; private set; } = null!;
    public string Provider { get; private set; } = null!;
    public InsurancePlanType Type { get; private set; }
    public decimal CoverageAmount { get; private set; }
    public decimal MonthlyPremium { get; private set; }

    // Retiring a plan doesn't delete it — existing enrollments still need to
    // resolve their PlanId to a real row for history. IsActive just controls
    // whether it's offered to new enrollments (see GetActivePlans).
    public bool IsActive { get; private set; }

    private InsurancePlan()
    {
        // EF Core
    }

    public static InsurancePlan Create(Guid tenantId, string name, string provider, InsurancePlanType type, decimal coverageAmount, decimal monthlyPremium)
    {
        Validate(name, provider, coverageAmount, monthlyPremium);

        return new InsurancePlan
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Provider = provider,
            Type = type,
            CoverageAmount = coverageAmount,
            MonthlyPremium = monthlyPremium,
            IsActive = true
        };
    }

    public void Update(string name, string provider, InsurancePlanType type, decimal coverageAmount, decimal monthlyPremium)
    {
        Validate(name, provider, coverageAmount, monthlyPremium);

        Name = name;
        Provider = provider;
        Type = type;
        CoverageAmount = coverageAmount;
        MonthlyPremium = monthlyPremium;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("This plan is already inactive.");

        IsActive = false;
    }

    public void Activate()
    {
        if (IsActive)
            throw new DomainException("This plan is already active.");

        IsActive = true;
    }

    private static void Validate(string name, string provider, decimal coverageAmount, decimal monthlyPremium)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Plan name is required.");
        if (string.IsNullOrWhiteSpace(provider))
            throw new DomainException("Provider is required.");
        if (coverageAmount < 0)
            throw new DomainException("Coverage amount cannot be negative.");
        if (monthlyPremium < 0)
            throw new DomainException("Monthly premium cannot be negative.");
    }
}
