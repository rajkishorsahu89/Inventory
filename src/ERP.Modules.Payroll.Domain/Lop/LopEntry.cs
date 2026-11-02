using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Lop;

public class LopEntry : Entity
{
    public Guid EmployeeId { get; private set; }
    public int Month { get; private set; }
    public int Year { get; private set; }
    public decimal LopDays { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private LopEntry() { }

    public static LopEntry Create(Guid tenantId, Guid employeeId, int month, int year, decimal lopDays, string? reason)
    {
        if (month < 1 || month > 12)
            throw new DomainException("Month must be between 1 and 12.");
        if (year < 2000)
            throw new DomainException("Invalid year.");
        if (lopDays <= 0)
            throw new DomainException("LOP days must be greater than zero.");

        return new LopEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Month = month,
            Year = year,
            LopDays = lopDays,
            Reason = reason,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(decimal lopDays, string? reason)
    {
        if (lopDays <= 0)
            throw new DomainException("LOP days must be greater than zero.");

        LopDays = lopDays;
        Reason = reason;
    }
}
