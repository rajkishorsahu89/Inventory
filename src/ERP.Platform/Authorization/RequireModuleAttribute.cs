using System.Security.Claims;
using ERP.Platform.Entitlement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// Usage: [RequireModule("HR")] on a controller or action — §3.4's "Module Entitlement"
// step. Runs as an authorization filter so an unentitled tenant never reaches the
// handler at all.
public class RequireModuleAttribute : TypeFilterAttribute
{
    public RequireModuleAttribute(string moduleCode) : base(typeof(RequireModuleFilter))
    {
        Arguments = new object[] { moduleCode };
    }
}

internal class RequireModuleFilter : IAsyncAuthorizationFilter
{
    private readonly string _moduleCode;
    private readonly IEntitlementService _entitlementService;

    public RequireModuleFilter(string moduleCode, IEntitlementService entitlementService)
    {
        _moduleCode = moduleCode;
        _entitlementService = entitlementService;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Skip for [AllowAnonymous] endpoints
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            return;

        var tenantClaim = context.HttpContext.User.FindFirst("tid")?.Value;
        if (!Guid.TryParse(tenantClaim, out var organisationId))
        {
            context.Result = new ForbidResult();
            return;
        }

        var hasModule = await _entitlementService.HasModule(
            organisationId, _moduleCode, context.HttpContext.RequestAborted);

        if (!hasModule)
        {
            context.Result = new ObjectResult(new { error = $"Module '{_moduleCode}' is not enabled for this organisation." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
