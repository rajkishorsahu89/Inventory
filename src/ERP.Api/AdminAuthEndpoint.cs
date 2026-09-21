using System.Security.Claims;
using ERP.Platform.Persistence;
using ERP.Platform.Sessions;
using ERP.Platform.Staff;
using Microsoft.AspNetCore.RateLimiting;

namespace ERP.Api;

// Real credential login for platform staff (§10.2) — separate from /api/login,
// issues under the "AdminAuth" JWT scheme (its own signing key/audience, see
// Program.cs) so a staff token structurally cannot satisfy a customer-org
// endpoint's default-scheme [Authorize], and vice versa. Staff accounts have no
// self-service signup (there is no equivalent of /api/signup for staff) — they're
// provisioned via api/admin/staff (StaffController) by an existing staff member, or
// for local bootstrap only, the dev-only /api/dev/platform-staff.
//
// Rate-limited by IP (Program.cs's "AuthEndpoints" policy) and, per account, by
// PlatformStaffUser.RecordFailedLogin/IsLockedOut — same reasoning as
// LoginEndpoint's customer-org version.
//
// Local TOTP MFA — same challenge shape as LoginEndpoint: a correct password with
// MFA enabled but no Code returns 200 { mfaRequired: true } rather than a failure;
// the client resubmits email+password+code, and a live TOTP code or an unused
// backup code both satisfy IPlatformStaffUserService.VerifyMfaCode.
public static class AdminAuthEndpoint
{
    public static void MapAdminAuthEndpoint(this WebApplication app)
    {
        app.MapPost("/api/admin/auth/login", async (
            IConfiguration configuration,
            IPlatformStaffUserService staffUserService,
            IPlatformStaffSessionService sessionService,
            PlatformDbContext db,
            HttpContext httpContext,
            AdminLoginRequest request,
            CancellationToken cancellationToken) =>
        {
            var user = await staffUserService.FindByEmail(request.Email, cancellationToken);
            if (user is null || !user.IsActive)
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);

            if (user.IsLockedOut())
                return Results.Json(new { error = "Too many failed attempts. Try again in a few minutes." }, statusCode: StatusCodes.Status429TooManyRequests);

            if (!staffUserService.VerifyPassword(user, request.Password))
            {
                user.RecordFailedLogin();
                await db.SaveChangesAsync(cancellationToken);
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);
            }

            if (user.MfaEnabled)
            {
                if (string.IsNullOrWhiteSpace(request.Code))
                    return Results.Ok(new { mfaRequired = true });

                if (!await staffUserService.VerifyMfaCode(user, request.Code, cancellationToken))
                {
                    user.RecordFailedLogin();
                    await db.SaveChangesAsync(cancellationToken);
                    return Results.Json(new { error = "Invalid authentication code." }, statusCode: StatusCodes.Status401Unauthorized);
                }
            }

            user.RecordSuccessfulLogin();
            await db.SaveChangesAsync(cancellationToken);

            var session = await sessionService.Create(
                user.Id,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var claims = new[]
            {
                new Claim("platform_staff", "true"),
                new Claim("staff_role", user.Role.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("sid", session.Id.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims, "AdminJwt");
            return Results.Ok(new { access_token = token, staffUserId = user.Id, role = user.Role.ToString() });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record AdminLoginRequest(string Email, string Password, string? Code = null);
