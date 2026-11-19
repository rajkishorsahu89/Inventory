using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class FinancialPeriod : Entity
{
    public int Year { get; private set; }
    public int Month { get; private set; }
    public bool IsClosed { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public string? ClosedBy { get; private set; }

    private FinancialPeriod() { }

    public static FinancialPeriod Create(Guid tenantId, int year, int month)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Year = year, Month = month };

    public void Close(string closedBy) { IsClosed = true; ClosedAt = DateTime.UtcNow; ClosedBy = closedBy; }
    public void Reopen() { IsClosed = false; ClosedAt = null; ClosedBy = null; }
}
