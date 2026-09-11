using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// Layers on top of [RequirePlatformStaff] (both should be present) for the subset
// of staff actions the Support tier shouldn't reach: inviting more staff,
// activating/deactivating a customer org's modules, extending a trial. See
// ERP.Platform.Staff.StaffRole for why this is a fixed two-tier check rather than
// the customer-org Role Permissions manager's fully customizable model.
public class RequireSuperAdminAttribute : TypeFilterAttribute
{
    public RequireSuperAdminAttribute() : base(typeof(RequireSuperAdminFilter))
    {
    }
}

internal class RequireSuperAdminFilter : IAsyncAuthorizationFilter
{
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var staffRole = context.HttpContext.User.FindFirst("staff_role")?.Value;

        if (staffRole != "SuperAdmin")
        {
            context.Result = new ObjectResult(new { error = "This action requires the SuperAdmin staff role." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        return Task.CompletedTask;
    }
}
