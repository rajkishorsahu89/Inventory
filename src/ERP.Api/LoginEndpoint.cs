using System.Security.Claims;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// Real credential login — resolves which organisation a person belongs to from
// their email alone (one email = one org in this MVP, no cross-org membership),
// verifies their password, and issues the same shape of JWT /api/signup does.
// Deliberately returns the same generic failure for "no such user" and "wrong
// password" so this doesn't double as an email-enumeration oracle.
public static class LoginEndpoint
{
    public static void MapLoginEndpoint(this WebApplication app)
    {
        app.MapPost("/api/login", async (
            IConfiguration configuration,
            IUserService userService,
            PlatformDbContext db,
            LoginRequest request,
            CancellationToken cancellationToken) =>
        {
            var user = await userService.FindByEmail(request.Email, cancellationToken);
            if (user is null || !user.IsActive || !userService.VerifyPassword(user, request.Password))
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);

            var claims = new[]
            {
                new Claim("tid", user.OrganisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims);
            var organisationName = await db.Organisations
                .Where(o => o.Id == user.OrganisationId)
                .Select(o => o.Name)
                .SingleAsync(cancellationToken);

            return Results.Ok(new { access_token = token, organisationId = user.OrganisationId, organisationName });
        });
    }
}

public record LoginRequest(string Email, string Password);
