using ERP.BuildingBlocks.Devices;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class DeviceTokenTests
{
    [Fact]
    public void Generate_ProducesADifferentRawTokenEachCall()
    {
        var (first, _) = DeviceToken.Generate();
        var (second, _) = DeviceToken.Generate();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Generate_HashMatchesHashOfTheRawToken()
    {
        var (rawToken, hash) = DeviceToken.Generate();

        Assert.Equal(DeviceToken.Hash(rawToken), hash);
    }

    [Fact]
    public void Hash_IsDeterministic()
    {
        var hash1 = DeviceToken.Hash("some-raw-token");
        var hash2 = DeviceToken.Hash("some-raw-token");

        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void Hash_DiffersForDifferentInputs()
    {
        var hash1 = DeviceToken.Hash("token-a");
        var hash2 = DeviceToken.Hash("token-b");

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Generate_RawTokenNeverEqualsItsOwnHash()
    {
        var (rawToken, hash) = DeviceToken.Generate();

        Assert.NotEqual(rawToken, hash);
    }
}
