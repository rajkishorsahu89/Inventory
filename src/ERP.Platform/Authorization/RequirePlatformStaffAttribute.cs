using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ERP.Platform.Authorization;

// §10.2: structurally parallel to RequireModule/RequirePermission, but checks a
// platform-staff claim — never an OrganisationId-scoped permission. A platform
// admin is not "a user with elevated permissions in some organisation," they're a
// different kind of principal entirely, issued by a separate identity path
// (Entra ID workforce accounts, §10.2 — never the customer-facing signup flow).
public class RequirePlatformStaffAttribute : TypeFilterAttribute
{
    public RequirePlatformStaffAttribute() : base(typeof(RequirePlatformStaffFilter))
    {
    }
}

internal class RequirePlatformStaffFilter : IAsyncAuthorizationFilter
{
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var isPlatformStaff = context.HttpContext.User.FindFirst("platform_staff")?.Value == "true";

        if (!isPlatformStaff)
        {
            context.Result = new ObjectResult(new { error = "Platform staff access required." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        return Task.CompletedTask;
    }
}
