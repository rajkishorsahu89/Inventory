using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Attendance;

public class AttendanceRecord : Entity
{
    public Guid EmployeeId { get; private set; }
    public DateOnly Date { get; private set; }
    public DateTime CheckInAt { get; private set; }
    public DateTime? CheckOutAt { get; private set; }
    public AttendanceSource Source { get; private set; }

    private readonly List<AttendanceSession> _sessions = new();
    public IReadOnlyCollection<AttendanceSession> Sessions => _sessions;

    private AttendanceRecord()
    {
        // EF Core
    }

    public static AttendanceRecord CheckIn(Guid tenantId, Guid employeeId, DateOnly date, AttendanceSource source)
    {
        var now = DateTime.UtcNow;
        var record = new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Date = date,
            CheckInAt = now,
            Source = source
        };
        record._sessions.Add(AttendanceSession.Create(record.Id, now, null));
        return record;
    }

    // An admin backfilling a day someone forgot to check in for at all — as
    // opposed to CheckIn, which always stamps "now", this takes explicit times so
    // a past day can be entered after the fact.
    public static AttendanceRecord CreateManual(
        Guid tenantId, Guid employeeId, DateOnly date, DateTime checkInAt, DateTime? checkOutAt, AttendanceSource source)
    {
        if (checkOutAt is not null && checkOutAt < checkInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        var record = new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Date = date,
            CheckInAt = checkInAt,
            CheckOutAt = checkOutAt,
            Source = source
        };
        record._sessions.Add(AttendanceSession.Create(record.Id, checkInAt, checkOutAt));
        return record;
    }

    public void CheckOut()
    {
        if (CheckOutAt is not null)
            throw new DomainException("This attendance record is already checked out.");

        var openSession = _sessions.SingleOrDefault(s => s.CheckOutAt is null)
            ?? throw new DomainException("No open session to check out.");

        var now = DateTime.UtcNow;
        openSession.Close(now);
        CheckOutAt = now;
    }

    // Re-check-in after a break (lunch, etc.) via self-service — as opposed to the
    // static CheckIn factory, which creates the day's FIRST record, this opens a
    // new session on an EXISTING one.
    public void Resume()
    {
        if (CheckOutAt is null)
            throw new DomainException("This employee has already checked in today.");

        _sessions.Add(AttendanceSession.Create(Id, DateTime.UtcNow, null));
        RefreshSummary();
    }

    // An admin correcting an existing record's times — e.g. someone checked in but
    // the system recorded the wrong time, or they forgot to check out and the
    // record needs a real check-out time filled in after the fact. This is an
    // authoritative override, so it replaces any biometric-derived session detail
    // wholesale rather than trying to reconcile it.
    public void Regularize(DateTime checkInAt, DateTime? checkOutAt)
    {
        if (checkOutAt is not null && checkOutAt < checkInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        CheckInAt = checkInAt;
        CheckOutAt = checkOutAt;

        _sessions.Clear();
        _sessions.Add(AttendanceSession.Create(Id, checkInAt, checkOutAt));
    }

    // A raw biometric punch carries no direction (in vs out) — only a timestamp —
    // so punches are paired by alternation: the first punch since the last closed
    // (or nonexistent) session opens a new one, and the next punch closes it. This
    // is what actually captures a lunch break or a mid-day site visit as two
    // sessions instead of collapsing the whole day into one [min, max] span.
    //
    // Punches must arrive in chronological PunchAt order for this to pair
    // correctly (the live push path already guarantees this per-punch, and
    // PullSyncService sorts a pulled batch before folding) — an out-of-order or
    // duplicate punch (at or before the latest timestamp already folded in) is a
    // no-op rather than corrupting the open/closed alternation.
    public void FoldBiometricPunch(DateTime punchAt)
    {
        var last = _sessions.OrderBy(s => s.CheckInAt).LastOrDefault();

        if (last is not null && punchAt <= (last.CheckOutAt ?? last.CheckInAt))
            return;

        if (last is null || last.CheckOutAt is not null)
            _sessions.Add(AttendanceSession.Create(Id, punchAt, null));
        else
            last.Close(punchAt);

        RefreshSummary();
    }

    // CheckOutAt reflects the LAST session's check-out only if that session is
    // closed — so it stays null while the employee is genuinely still in the
    // current session, including immediately after a lunch-break check-in.
    private void RefreshSummary()
    {
        CheckInAt = _sessions.Min(s => s.CheckInAt);
        CheckOutAt = _sessions.OrderBy(s => s.CheckInAt).Last().CheckOutAt;
    }
}
