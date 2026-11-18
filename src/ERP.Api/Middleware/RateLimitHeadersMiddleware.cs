using System.Threading.RateLimiting;

namespace ERP.Api.Middleware;

// Applies the general API rate limit and emits X-RateLimit-* headers on every
// response so clients know how much quota is left without waiting for a 429.
//
// Uses a singleton PartitionedRateLimiter<HttpContext> (registered in Program.cs)
// so GetStatistics() is callable after AcquireAsync — the built-in UseRateLimiter
// middleware does not expose statistics to downstream middleware.
public class RateLimitHeadersMiddleware(
    RequestDelegate next,
    PartitionedRateLimiter<HttpContext> limiter)
{
    private const int Limit = 300;

    public async Task InvokeAsync(HttpContext context)
    {
        // Auth endpoints have their own tighter policy via RequireRateLimiting.
        // Skip double-counting them here.
        if (context.Request.Path.StartsWithSegments("/api/login")
            || context.Request.Path.StartsWithSegments("/api/signup")
            || context.Request.Path.StartsWithSegments("/api/password-reset")
            || context.Request.Path.StartsWithSegments("/api/admin/auth")
            || context.Request.Path.StartsWithSegments("/api/admin/password-reset")
            || context.Request.Path.StartsWithSegments("/api/public"))
        {
            await next(context);
            return;
        }

        using var lease = await limiter.AcquireAsync(context, permitCount: 1, context.RequestAborted);

        var stats = limiter.GetStatistics(context);
        var remaining = stats?.CurrentAvailablePermits ?? 0;
        var resetSecs = 60; // sliding window is 1 minute

        context.Response.Headers["X-RateLimit-Limit"]     = Limit.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = remaining.ToString();
        context.Response.Headers["X-RateLimit-Reset"]     = resetSecs.ToString();
        context.Response.Headers["X-RateLimit-Policy"]    = "sliding-window";

        if (!lease.IsAcquired)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = resetSecs.ToString();
            await context.Response.WriteAsJsonAsync(new { error = "Too many requests. Please slow down." });
            return;
        }

        await next(context);
    }
}
