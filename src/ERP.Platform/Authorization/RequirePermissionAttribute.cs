using System.Security.Claims;
using ERP.Platform.Entitlement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// Usage: [RequirePermission("Employee.Create")] on an action — §3.4's
// "Business Authorization" step, layered on top of [RequireModule].
public class RequirePermissionAttribute : TypeFilterAttribute
{
    public RequirePermissionAttribute(string permissionCode) : base(typeof(RequirePermissionFilter))
    {
        Arguments = new object[] { permissionCode };
    }
}

internal class RequirePermissionFilter : IAsyncAuthorizationFilter
{
    private readonly string _permissionCode;
    private readonly IEntitlementService _entitlementService;

    public RequirePermissionFilter(string permissionCode, IEntitlementService entitlementService)
    {
        _permissionCode = permissionCode;
        _entitlementService = entitlementService;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Skip for [AllowAnonymous] endpoints
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            return;

        var user = context.HttpContext.User;
        var tenantClaim = user.FindFirst("tid")?.Value;
        var userClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(tenantClaim, out var organisationId) || !Guid.TryParse(userClaim, out var userId))
        {
            context.Result = new ForbidResult();
            return;
        }

        var hasPermission = await _entitlementService.HasPermission(
            userId, organisationId, _permissionCode, context.HttpContext.RequestAborted);

        if (!hasPermission)
        {
            context.Result = new ObjectResult(new { error = $"Missing permission '{_permissionCode}'." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
