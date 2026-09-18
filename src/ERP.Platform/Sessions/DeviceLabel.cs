namespace ERP.Platform.Sessions;

// Turns a raw User-Agent header into something a person can recognise at a
// glance ("Chrome on Windows") for the sessions list — not a full UA parser,
// just enough substring sniffing to cover the browsers/platforms this app's
// users actually show up with. Falls back to null (rendered as "Unknown
// device" by the frontend) rather than guessing wrong.
public static class DeviceLabel
{
    public static string? FromUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return null;

        var browser = userAgent switch
        {
            _ when userAgent.Contains("Edg/") => "Edge",
            _ when userAgent.Contains("Chrome/") => "Chrome",
            _ when userAgent.Contains("Firefox/") => "Firefox",
            _ when userAgent.Contains("Safari/") && !userAgent.Contains("Chrome/") => "Safari",
            _ => null
        };

        var os = userAgent switch
        {
            _ when userAgent.Contains("Windows") => "Windows",
            _ when userAgent.Contains("Mac OS X") => "macOS",
            _ when userAgent.Contains("Android") => "Android",
            _ when userAgent.Contains("iPhone") || userAgent.Contains("iPad") => "iOS",
            _ when userAgent.Contains("Linux") => "Linux",
            _ => null
        };

        return (browser, os) switch
        {
            (not null, not null) => $"{browser} on {os}",
            (not null, null) => browser,
            (null, not null) => os,
            _ => null
        };
    }
}
