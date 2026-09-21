using System.Security.Claims;
using ERP.Platform.Sessions;
using ERP.Platform.Staff;
using ERP.Platform.Subscriptions;

namespace ERP.Api;

// Development-only convenience: issues a JWT signed with the local dev key so the
// API can be exercised without a real Entra External ID tenant configured. Signup
// itself (SubscriptionService.SignUp — Organisation, trial, module activation,
// Admin role, §3.7) is the same real path /api/signup uses; only the identity
// generation and token issuance here are a stand-in for a real IdP.
public static class DevTokenEndpoint
{
    private const string DefaultPlanCode = "HRMS_ENTERPRISE";

    public static void MapDevTokenEndpoint(this WebApplication app)
    {
        app.MapPost("/api/dev/token", async (
            IConfiguration configuration,
            SubscriptionService subscriptionService,
            IUserSessionService sessionService,
            HttpContext httpContext,
            Guid? tenantId,
            CancellationToken cancellationToken) =>
        {
            var organisationId = tenantId ?? Guid.NewGuid();
            var userId = Guid.NewGuid();

            await subscriptionService.SignUp(
                organisationId, userId, "Dev Organisation", DefaultPlanCode,
                $"dev+{userId:N}@example.com", "DevPassword123!", "Dev", "User", cancellationToken);

            var session = await sessionService.Create(
                organisationId, userId,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim("sid", session.Id.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims);
            return Results.Ok(new { access_token = token, tenantId = organisationId });
        });

        // Platform staff, not a tenant user (§10.2) — cross-tenant, no "tid" claim.
        // Unlike the old version of this endpoint, this goes through the real
        // PlatformStaffUser table and the real AdminAuth JWT scheme (see
        // AdminAuthEndpoint) rather than minting a bare claim under the customer
        // scheme; it's a dev convenience for *provisioning* a staff account (there's
        // no self-service staff signup), not a shortcut around real staff identity.
        // Creates the account if the email doesn't exist yet, then logs in.
        app.MapPost("/api/dev/platform-staff", async (
            IConfiguration configuration,
            IPlatformStaffUserService staffUserService,
            IPlatformStaffSessionService sessionService,
            HttpContext httpContext,
            DevPlatformStaffRequest request,
            CancellationToken cancellationToken) =>
        {
            var existing = await staffUserService.FindByEmail(request.Email, cancellationToken);
            if (existing is null)
            {
                // Defaults to SuperAdmin: this is a local bootstrap tool, and the
                // very first staff account needs full access to invite anyone else
                // (StaffController.Invite is [RequireSuperAdmin]) — a real deployment
                // provisions its first SuperAdmin some other way, this just stands in
                // for that the same way /api/dev/token stands in for a real IdP.
                await staffUserService.Create(request.Email, request.FirstName, request.LastName, request.Password, request.Role ?? StaffRole.SuperAdmin, cancellationToken);
                existing = await staffUserService.FindByEmail(request.Email, cancellationToken);
            }
            else if (!staffUserService.VerifyPassword(existing, request.Password))
            {
                return Results.Json(new { error = "A staff user with this email already exists with a different password." }, statusCode: StatusCodes.Status409Conflict);
            }

            var session = await sessionService.Create(
                existing!.Id,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var claims = new[]
            {
                new Claim("platform_staff", "true"),
                new Claim("staff_role", existing.Role.ToString()),
                new Claim(ClaimTypes.NameIdentifier, existing.Id.ToString()),
                new Claim(ClaimTypes.Email, existing.Email),
                new Claim("sid", session.Id.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims, "AdminJwt");
            return Results.Ok(new { access_token = token, staffUserId = existing.Id, role = existing.Role.ToString() });
        });

        app.MapGet("/api/dev/whoami", (ClaimsPrincipal user) =>
            Results.Ok(user.Claims.Select(c => new { c.Type, c.Value }))).RequireAuthorization();
    }
}

public record DevPlatformStaffRequest(string Email, string Password, string FirstName, string LastName, StaffRole? Role = null);
