using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.SalaryStructures;

public class SalaryStructure : Entity
{
    public Guid EmployeeId { get; private set; }
    public decimal Basic { get; private set; }
    public decimal Hra { get; private set; }
    public decimal SpecialAllowance { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    public decimal Gross => Basic + Hra + SpecialAllowance;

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
        DateOnly effectiveFrom)
    {
        if (basic <= 0)
            throw new DomainException("Basic salary must be greater than zero.");

        if (hra < 0 || specialAllowance < 0)
            throw new DomainException("Salary components cannot be negative.");

        return new SalaryStructure
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Basic = basic,
            Hra = hra,
            SpecialAllowance = specialAllowance,
            EffectiveFrom = effectiveFrom
        };
    }
}
