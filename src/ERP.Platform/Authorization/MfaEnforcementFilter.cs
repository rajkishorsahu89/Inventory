using System.Security.Claims;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// Global MVC filter (registered once in Program.cs, not per-action like
// RequirePermissionFilter) — an org that has turned on
// Organisation.RequireMfaForAllUsers blocks every controller action for a user
// who hasn't set up MFA yet, except the [AllowWithoutMfa] self-service surface
// they need to actually comply. Minimal API endpoints (login/signup/dev-token)
// never go through MVC filters at all, so they're untouched by this — a user who
// hasn't set up MFA can still sign in, they just can't do anything else until
// they have.
//
// Scoped to the default customer-org scheme the same way RequirePermissionFilter
// scopes itself: by requiring both "tid" and the NameIdentifier claim to parse as
// guids. AdminAuth tokens have no "tid"; CandidateAuth tokens have "tid" but no
// NameIdentifier (they use "candidate_id" instead) — both fall through to "allow"
// here rather than being forbidden, since this policy has nothing to say about
// platform staff or candidates.
public class MfaEnforcementFilter : IAsyncAuthorizationFilter
{
    private readonly IUserService _userService;

    public MfaEnforcementFilter(IUserService userService)
    {
        _userService = userService;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor descriptor) return;

        var hasExemption = descriptor.MethodInfo.GetCustomAttributes(typeof(AllowWithoutMfaAttribute), true).Length > 0
            || descriptor.ControllerTypeInfo.GetCustomAttributes(typeof(AllowWithoutMfaAttribute), true).Length > 0;
        if (hasExemption) return;

        var user = context.HttpContext.User;
        var tenantClaim = user.FindFirst("tid")?.Value;
        var userClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(tenantClaim, out _) || !Guid.TryParse(userClaim, out var userId)) return;

        var requiresSetup = await _userService.RequiresMfaSetup(userId, context.HttpContext.RequestAborted);
        if (requiresSetup)
        {
            context.Result = new ObjectResult(new { error = "Your organisation requires two-factor authentication to be set up.", code = "mfa_setup_required" })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
