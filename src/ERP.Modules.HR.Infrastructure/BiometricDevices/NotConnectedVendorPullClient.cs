using ERP.Modules.HR.Domain.BiometricDevices;

namespace ERP.Modules.HR.Infrastructure.BiometricDevices;

// The only IVendorPullClient implementation today — see the interface's own doc
// comment for what replacing this with a real vendor adapter looks like. Always
// reports Connected=false with an honest, provider-named reason — the exact same
// wording the frontend's "Sync now" action previously hardcoded, now coming from
// the real code path instead, so a future real adapter needs zero frontend changes.
public class NotConnectedVendorPullClient : IVendorPullClient
{
    public Task<VendorPullResult> PullPunchesSince(
        BiometricDevice device, string? decryptedVendorApiCredential, DateTime? since, CancellationToken cancellationToken)
        => Task.FromResult(new VendorPullResult(
            Connected: false,
            ErrorMessage: $"Pull-mode sync for {device.Provider} isn't implemented yet.",
            Punches: Array.Empty<VendorPunch>()));
}
