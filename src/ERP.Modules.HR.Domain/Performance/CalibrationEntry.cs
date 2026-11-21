using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

public class CalibrationEntry : Entity
{
    public Guid SessionId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public decimal OriginalRating { get; private set; }
    public decimal CalibratedRating { get; private set; }
    public string? Notes { get; private set; }

    private CalibrationEntry() { }

    internal static CalibrationEntry Create(
        Guid tenantId, Guid sessionId, Guid employeeId,
        decimal originalRating, decimal calibratedRating, string? notes)
    {
        return new CalibrationEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SessionId = sessionId,
            EmployeeId = employeeId,
            OriginalRating = originalRating,
            CalibratedRating = calibratedRating,
            Notes = notes?.Trim()
        };
    }

    internal void Update(decimal calibratedRating, string? notes)
    {
        CalibratedRating = calibratedRating;
        Notes = notes?.Trim();
    }
}
