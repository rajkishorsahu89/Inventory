using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

public class CalibrationSession : Entity
{
    public string Title { get; private set; } = null!;
    public DateOnly PeriodStart { get; private set; }
    public DateOnly PeriodEnd { get; private set; }
    public CalibrationStatus Status { get; private set; }
    public Guid FacilitatorUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    private readonly List<CalibrationEntry> _entries = new();
    public IReadOnlyList<CalibrationEntry> Entries => _entries.AsReadOnly();

    private CalibrationSession() { }

    public static CalibrationSession Create(
        Guid tenantId, string title, DateOnly periodStart, DateOnly periodEnd, Guid facilitatorUserId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Calibration session title is required.");
        if (periodEnd < periodStart)
            throw new DomainException("Period end cannot be before period start.");
        if (facilitatorUserId == Guid.Empty)
            throw new DomainException("Facilitator is required.");

        return new CalibrationSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = title.Trim(),
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            FacilitatorUserId = facilitatorUserId,
            Status = CalibrationStatus.Open,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpsertEntry(Guid employeeId, decimal originalRating, decimal calibratedRating, string? notes)
    {
        if (Status != CalibrationStatus.Open)
            throw new DomainException("Cannot modify a closed calibration session.");
        if (calibratedRating is < 1 or > 5)
            throw new DomainException("Calibrated rating must be between 1 and 5.");

        var existing = _entries.FirstOrDefault(e => e.EmployeeId == employeeId);
        if (existing is not null)
            existing.Update(calibratedRating, notes);
        else
            _entries.Add(CalibrationEntry.Create(TenantId, Id, employeeId, originalRating, calibratedRating, notes));
    }

    public void Close()
    {
        if (Status != CalibrationStatus.Open)
            throw new DomainException("Session is already closed.");
        Status = CalibrationStatus.Closed;
        ClosedAt = DateTime.UtcNow;
    }
}
