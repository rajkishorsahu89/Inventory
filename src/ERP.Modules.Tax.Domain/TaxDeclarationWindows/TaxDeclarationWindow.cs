namespace ERP.Modules.Tax.Domain.TaxDeclarationWindows;

public class TaxDeclarationWindow
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public Guid OpenedBy { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public Guid? ClosedBy { get; private set; }

    public bool IsOpen => ClosedAt is null && DateTime.UtcNow >= StartsAt && DateTime.UtcNow <= EndsAt;

    private TaxDeclarationWindow() { }

    public static TaxDeclarationWindow Open(Guid tenantId, int financialYearStartYear, Guid openedByUserId, DateTime startsAt, DateTime endsAt)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FinancialYearStartYear = financialYearStartYear,
            OpenedAt = DateTime.UtcNow,
            OpenedBy = openedByUserId,
            StartsAt = startsAt,
            EndsAt = endsAt,
        };

    public void UpdateSchedule(DateTime startsAt, DateTime endsAt)
    {
        if (ClosedAt is not null) throw new InvalidOperationException("Cannot update a closed window.");
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public void Close(Guid closedByUserId)
    {
        if (ClosedAt is not null) throw new InvalidOperationException("This window is already closed.");
        ClosedAt = DateTime.UtcNow;
        ClosedBy = closedByUserId;
    }
}
