using System.Security.Claims;
using ERP.Platform.Staff;

namespace ERP.Api;

// Real credential login for platform staff (§10.2) — separate from /api/login,
// issues under the "AdminAuth" JWT scheme (its own signing key/audience, see
// Program.cs) so a staff token structurally cannot satisfy a customer-org
// endpoint's default-scheme [Authorize], and vice versa. Staff accounts have no
// self-service signup (there is no equivalent of /api/signup for staff) — they're
// provisioned directly, today only via the dev-only /api/dev/platform-staff.
public static class AdminAuthEndpoint
{
    public static void MapAdminAuthEndpoint(this WebApplication app)
    {
        app.MapPost("/api/admin/auth/login", async (
            IConfiguration configuration,
            IPlatformStaffUserService staffUserService,
            AdminLoginRequest request,
            CancellationToken cancellationToken) =>
        {
            var user = await staffUserService.FindByEmail(request.Email, cancellationToken);
            if (user is null || !user.IsActive || !staffUserService.VerifyPassword(user, request.Password))
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);

            var claims = new[]
            {
                new Claim("platform_staff", "true"),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email)
            };

            var token = JwtTokenIssuer.Issue(configuration, claims, "AdminJwt");
            return Results.Ok(new { access_token = token, staffUserId = user.Id });
        });
    }
}

public record AdminLoginRequest(string Email, string Password);
