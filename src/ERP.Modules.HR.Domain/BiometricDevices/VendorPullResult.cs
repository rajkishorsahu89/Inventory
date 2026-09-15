namespace ERP.Modules.HR.Domain.BiometricDevices;

// Connected=false must never come with punches — a client that can't actually
// reach the vendor has nothing real to report, and PullSyncService relies on this
// to decide whether it's honest to stamp LastSyncedAt at all.
public record VendorPullResult(bool Connected, string? ErrorMessage, IReadOnlyList<VendorPunch> Punches);
