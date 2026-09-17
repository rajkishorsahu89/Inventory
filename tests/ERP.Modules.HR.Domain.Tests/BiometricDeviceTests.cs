using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.BiometricDevices;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class BiometricDeviceTests
{
    [Fact]
    public void Register_WithValidLabel_ReturnsDeviceAndRawToken()
    {
        var (device, rawToken) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.Equal("Main Gate", device.Label);
        Assert.True(device.IsEnabled);
        Assert.NotEmpty(rawToken);
    }

    [Fact]
    public void Register_TokenHashIsNotTheRawToken()
    {
        var (device, rawToken) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.NotEqual(rawToken, device.TokenHash);
    }

    [Fact]
    public void Register_WithEmptyLabel_ThrowsDomainException()
        => Assert.Throws<DomainException>(
            () => BiometricDevice.Register(Guid.NewGuid(), "", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push));

    [Fact]
    public void RegenerateToken_ChangesTokenHash_AndReturnsANewRawToken()
    {
        var (device, originalRawToken) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        var originalHash = device.TokenHash;

        var newRawToken = device.RegenerateToken();

        Assert.NotEqual(originalHash, device.TokenHash);
        Assert.NotEqual(originalRawToken, newRawToken);
    }

    [Fact]
    public void Disable_ThenEnable_TogglesIsEnabled()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        device.Disable();
        Assert.False(device.IsEnabled);

        device.Enable();
        Assert.True(device.IsEnabled);
    }

    [Fact]
    public void RecordSync_SetsLastSyncedAt()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        Assert.Null(device.LastSyncedAt);

        device.RecordSync();

        Assert.NotNull(device.LastSyncedAt);
    }

    [Fact]
    public void UpdateConfig_WithEmptyLabel_ThrowsDomainException()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.Throws<DomainException>(() => device.UpdateConfig("", null, BiometricDeviceSyncMode.Push));
    }

    [Fact]
    public void UpdateConfig_WithValidValues_UpdatesFields()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        var branchId = Guid.NewGuid();

        device.UpdateConfig("Branch Gate", branchId, BiometricDeviceSyncMode.ScheduledPull);

        Assert.Equal("Branch Gate", device.Label);
        Assert.Equal(branchId, device.BranchId);
        Assert.Equal(BiometricDeviceSyncMode.ScheduledPull, device.SyncMode);
    }

    [Fact]
    public void IsStale_NeverSynced_RecentlyCreated_IsFalse()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.False(device.IsStale(DateTime.UtcNow));
    }

    [Fact]
    public void IsStale_NeverSynced_CreatedOver24HoursAgo_IsTrue()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.True(device.IsStale(DateTime.UtcNow.AddHours(25)));
    }

    [Fact]
    public void IsStale_RecentlySynced_IsFalse()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        device.RecordSync();

        Assert.False(device.IsStale(DateTime.UtcNow.AddHours(1)));
    }

    [Fact]
    public void IsStale_DisabledDevice_IsNeverStale()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        device.Disable();

        Assert.False(device.IsStale(DateTime.UtcNow.AddHours(48)));
    }

    // Scheduled-pull devices now go through BiometricPullSyncWorker, which calls
    // RecordSync() on every tick it reaches the vendor client (even a not-connected
    // stub response updates nothing — see PullSyncService) — so staleness applies
    // to both sync modes; a pull device stuck on the not-connected stub correctly
    // goes stale, since nothing is actually syncing for it.
    [Fact]
    public void IsStale_ScheduledPullDevice_RecentlyCreated_IsFalse()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.ScheduledPull);

        Assert.False(device.IsStale(DateTime.UtcNow));
    }

    [Fact]
    public void IsStale_ScheduledPullDevice_CreatedOver24HoursAgo_IsTrue()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.ScheduledPull);

        Assert.True(device.IsStale(DateTime.UtcNow.AddHours(48)));
    }

    [Fact]
    public void Register_WithoutVendorApiCredential_LeavesItNull()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        Assert.Null(device.VendorApiCredentialProtected);
    }

    [Fact]
    public void Register_WithVendorApiCredential_StoresTheAlreadyProtectedValue()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.Suprema, BiometricDeviceSyncMode.ScheduledPull,
            "protected-ciphertext");

        Assert.Equal("protected-ciphertext", device.VendorApiCredentialProtected);
    }

    [Fact]
    public void SetVendorApiCredential_WithValue_SetsIt()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        device.SetVendorApiCredential("protected-ciphertext");

        Assert.Equal("protected-ciphertext", device.VendorApiCredentialProtected);
    }

    [Fact]
    public void SetVendorApiCredential_WithNull_ClearsIt()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push,
            "protected-ciphertext");

        device.SetVendorApiCredential(null);

        Assert.Null(device.VendorApiCredentialProtected);
    }

    [Fact]
    public void RecordStaleAlertSent_SetsTheTimestamp()
    {
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);

        device.RecordStaleAlertSent();

        Assert.NotNull(device.StaleAlertSentAt);
    }

    [Fact]
    public void RecordSync_ClearsAPreviouslySetStaleAlert()
    {
        // The guard DeadDeviceAlertWorker checks (IsStale && StaleAlertSentAt is
        // null) must reset on recovery — otherwise a device that goes stale again
        // after its first outage would never alert a second time.
        var (device, _) = BiometricDevice.Register(
            Guid.NewGuid(), "Main Gate", null, BiometricDeviceProvider.ZkTeco, BiometricDeviceSyncMode.Push);
        device.RecordStaleAlertSent();

        device.RecordSync();

        Assert.Null(device.StaleAlertSentAt);
    }
}
