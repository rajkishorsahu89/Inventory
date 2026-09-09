using ERP.BuildingBlocks.Domain;

namespace ERP.Api.Middleware;

// Maps domain-rule violations to 400 instead of letting them surface as an
// unhandled 500 — every module's DomainException (duplicate check-in, already
// offboarded, etc.) funnels through here the same way.
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
    }
}
