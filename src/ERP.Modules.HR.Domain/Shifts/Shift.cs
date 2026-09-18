using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Shifts;

// A defined work schedule (e.g. "General 9-6", "Night 10pm-7am") an employee can
// be assigned to (Employee.ShiftId) — same "real, admin-managed record rather
// than a free-text field" reasoning as Department/Designation/Branch. GraceMinutes
// is how late a check-in can be before it counts as late for reporting (see
// AttendanceReadService), not enforced as a hard rule anywhere.
public class Shift : Entity
{
    public string Name { get; private set; } = null!;
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int GraceMinutes { get; private set; }

    private Shift()
    {
        // EF Core
    }

    public static Shift Create(Guid tenantId, string name, TimeOnly startTime, TimeOnly endTime, int graceMinutes)
    {
        Validate(name, graceMinutes);

        return new Shift
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            StartTime = startTime,
            EndTime = endTime,
            GraceMinutes = graceMinutes
        };
    }

    public void Update(string name, TimeOnly startTime, TimeOnly endTime, int graceMinutes)
    {
        Validate(name, graceMinutes);

        Name = name;
        StartTime = startTime;
        EndTime = endTime;
        GraceMinutes = graceMinutes;
    }

    private static void Validate(string name, int graceMinutes)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Shift name is required.");
        if (graceMinutes < 0)
            throw new DomainException("Grace period cannot be negative.");
    }
}
