using ERP.Platform.Sessions;
using Xunit;

namespace ERP.Platform.Tests;

public class UserSessionTests
{
    [Fact]
    public void Create_IsActiveUntilExpiryOrRevocation()
    {
        var session = UserSession.Create(Guid.NewGuid(), Guid.NewGuid(), "Chrome on Windows", "127.0.0.1", DateTime.UtcNow.AddHours(1));

        Assert.True(session.IsActive);
    }

    [Fact]
    public void Create_PastExpiry_IsNotActive()
    {
        var session = UserSession.Create(Guid.NewGuid(), Guid.NewGuid(), null, null, DateTime.UtcNow.AddSeconds(-1));

        Assert.False(session.IsActive);
    }

    [Fact]
    public void Revoke_IsNotActive()
    {
        var session = UserSession.Create(Guid.NewGuid(), Guid.NewGuid(), null, null, DateTime.UtcNow.AddHours(1));

        session.Revoke();

        Assert.False(session.IsActive);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36", "Chrome on Windows")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 14_1) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.1 Safari/605.1.15", "Safari on macOS")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36", "Chrome on Linux")]
    [InlineData(null, null)]
    [InlineData("", null)]
    public void FromUserAgent_ExtractsBrowserAndOs(string? userAgent, string? expected)
    {
        Assert.Equal(expected, DeviceLabel.FromUserAgent(userAgent));
    }
}
