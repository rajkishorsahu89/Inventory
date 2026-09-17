using ERP.Modules.HR.Domain.BiometricDevices;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class BiometricPunchEventTests
{
    [Fact]
    public void Record_WithNoDeviceEventId_LeavesItNull()
    {
        var punchEvent = BiometricPunchEvent.Record(
            Guid.NewGuid(), Guid.NewGuid(), "U0001", DateTime.UtcNow, employeeId: null, deviceEventId: null);

        Assert.Null(punchEvent.DeviceEventId);
    }

    [Fact]
    public void Record_WithDeviceEventId_CarriesItThrough()
    {
        var punchEvent = BiometricPunchEvent.Record(
            Guid.NewGuid(), Guid.NewGuid(), "U0001", DateTime.UtcNow, employeeId: null, deviceEventId: "evt-1");

        Assert.Equal("evt-1", punchEvent.DeviceEventId);
    }
}
