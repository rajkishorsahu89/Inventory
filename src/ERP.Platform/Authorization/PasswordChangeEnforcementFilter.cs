using System.Security.Claims;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// Mirror of MfaEnforcementFilter: a login created with a system-generated
// temporary password (HR's "invite on create employee" flow — see
// EmployeeInvitedEventHandler) blocks every controller action until it's been
// replaced, except the [AllowWithoutPasswordChange] self-service surface needed
// to actually replace it. Team's own Invite flow never sets MustChangePassword,
// so it's untouched by this filter.
public class PasswordChangeEnforcementFilter : IAsyncAuthorizationFilter
{
    private readonly IUserService _userService;

    public PasswordChangeEnforcementFilter(IUserService userService)
    {
        _userService = userService;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor descriptor) return;

        var hasExemption = descriptor.MethodInfo.GetCustomAttributes(typeof(AllowWithoutPasswordChangeAttribute), true).Length > 0
            || descriptor.ControllerTypeInfo.GetCustomAttributes(typeof(AllowWithoutPasswordChangeAttribute), true).Length > 0;
        if (hasExemption) return;

        var user = context.HttpContext.User;
        var tenantClaim = user.FindFirst("tid")?.Value;
        var userClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(tenantClaim, out _) || !Guid.TryParse(userClaim, out var userId)) return;

        var requiresChange = await _userService.RequiresPasswordChange(userId, context.HttpContext.RequestAborted);
        if (requiresChange)
        {
            context.Result = new ObjectResult(new { error = "You must change your temporary password before continuing.", code = "password_change_required" })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
