namespace ERP.Api.Middleware;

// Adds defence-in-depth HTTP security headers to every API response.
// None of these headers require the app to change its behaviour — they constrain
// what the browser is permitted to do with the response.
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Prevent MIME-type sniffing — treat Content-Type as authoritative.
        headers["X-Content-Type-Options"] = "nosniff";

        // Deny embedding in <iframe>/<frame>/<object> — blocks clickjacking.
        headers["X-Frame-Options"] = "DENY";

        // Force HTTPS for 1 year once seen (browsers will refuse HTTP after first visit).
        // includeSubDomains covers any sub-domain that might serve the API.
        // Only meaningful when the API is behind HTTPS; harmless but inert over HTTP.
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";

        // Don't send the Referer header when navigating away (avoids leaking JWT
        // in query strings or internal URL structure to third-party origins).
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        // Restrict browser feature APIs — the API server has no need for geolocation,
        // camera, microphone, payment etc. in its own responses.
        headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=(), payment=()";

        // Content Security Policy — the API returns JSON, not HTML pages (except the
        // SignalR negotiate handshake and OpenAPI UI). Locking down what can run
        // reduces risk if a misconfigured endpoint ever echoes user input as HTML.
        // 'self' allows the OpenAPI UI's own inline scripts; default-src 'none'
        // blocks everything else. Adjust if you add a Swagger UI with CDN assets.
        headers["Content-Security-Policy"] =
            "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; frame-ancestors 'none'";

        // Remove the Server header added by Kestrel/IIS — no need to advertise
        // the server stack to attackers (belt-and-suspenders; also set in appsettings).
        headers.Remove("Server");
        headers["X-Powered-By"] = string.Empty; // suppress IIS/Kestrel if present

        await next(context);
    }
}
