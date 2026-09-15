namespace ERP.Modules.HR.Domain.BiometricDevices;

// Push: the device calls us (its own "push server URL" setting points at our
// device-punch endpoint) — provider-agnostic, works for all 10 providers today.
// ScheduledPull: we'd call the vendor's own cloud API on a timer (Suprema/Matrix
// COSEC-style) — selectable here, but no vendor integration exists yet (see the
// plan's "Explicitly Deferred"). Kept as a real enum value now so a device can be
// configured for it ahead of that work landing, rather than not modeling it at all.
public enum BiometricDeviceSyncMode
{
    Push,
    ScheduledPull
}
