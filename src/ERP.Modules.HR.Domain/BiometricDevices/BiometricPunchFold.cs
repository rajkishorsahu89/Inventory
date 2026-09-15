namespace ERP.Modules.HR.Domain.BiometricDevices;

// Pure computation behind "first punch of the day = check-in, last = check-out"
// (the biometric-devices plan's decision 1): folds one new punch into the
// [min, max] of every punch seen so far for the day, regardless of arrival order.
// Kept separate from RecordDevicePunchCommandHandler (which owns the DB
// orchestration) so this — the one piece of real business logic in the whole
// punch-ingestion path — is directly unit-testable without a repository.
public static class BiometricPunchFold
{
    public static (DateTime CheckInAt, DateTime? CheckOutAt) Apply(DateTime existingCheckInAt, DateTime? existingCheckOutAt, DateTime punchAt)
    {
        // When CheckOutAt is still null, only one punch value has been recorded so
        // far (stored in CheckInAt) — its own max is itself, not "no max", or an
        // out-of-order later-arriving-first punch would compare against nothing
        // and silently lose the already-recorded value instead of folding it in.
        var existingMax = existingCheckOutAt ?? existingCheckInAt;

        var checkInAt = punchAt < existingCheckInAt ? punchAt : existingCheckInAt;
        var max = punchAt > existingMax ? punchAt : existingMax;

        // Still just one distinct timestamp overall (e.g. an exact-duplicate
        // punch) — leave CheckOutAt null rather than setting it equal to CheckInAt.
        var checkOutAt = max == checkInAt ? (DateTime?)null : max;

        return (checkInAt, checkOutAt);
    }
}
