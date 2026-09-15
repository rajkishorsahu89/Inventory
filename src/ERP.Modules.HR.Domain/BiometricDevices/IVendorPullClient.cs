namespace ERP.Modules.HR.Domain.BiometricDevices;

// The extension point for a real per-vendor cloud-API pull integration. Exactly
// one implementation exists today (Infrastructure's NotConnectedVendorPullClient,
// which always reports Connected=false with an honest reason) — no vendor's
// actual API has been integrated against yet, and this codebase deliberately
// never fakes a sync it can't really perform. Building a genuine Suprema/Matrix
// COSEC/etc. adapter means writing a new class against this same interface,
// verified against that vendor's real API (not guessed), and swapping the DI
// registration in AddHrModule — nothing else in the punch-ingestion pipeline
// (PullSyncService, RecordDevicePunchCommand, BiometricPunchFold) needs to change.
public interface IVendorPullClient
{
    Task<VendorPullResult> PullPunchesSince(
        BiometricDevice device, string? decryptedVendorApiCredential, DateTime? since, CancellationToken cancellationToken);
}
