using System.Security.Claims;
using ERP.Platform.Persistence;
using ERP.Platform.Sessions;
using ERP.Platform.Users;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// Real credential login — resolves which organisation a person belongs to from
// their email alone (one email = one org in this MVP, no cross-org membership),
// verifies their password, and issues the same shape of JWT /api/signup does.
// Deliberately returns the same generic failure for "no such user" and "wrong
// password" so this doesn't double as an email-enumeration oracle.
//
// Local TOTP MFA (§6.6, external Entra federation deferred): when the user has MFA
// enabled, a correct password alone isn't enough. Submitting without a Code
// returns 200 with { mfaRequired: true } (not a failure — the password was right,
// there's just one more step) so the form can prompt for a code without the app's
// generic 401 handling kicking in; the client then resubmits the same
// email+password plus the code — a live TOTP code or an unused backup code both
// work (IUserService.VerifyMfaCode). A present-but-wrong code fails the same way a
// wrong password does (generic 401), which is deliberate: it's the same "you
// didn't fully prove who you are" outcome from the client's point of view.
//
// Rate-limited by IP (Program.cs's "AuthEndpoints" policy) and, per account, by
// User.RecordFailedLogin/IsLockedOut — every failed step here (bad password OR bad
// code) counts as one attempt; a correct password with MFA still pending
// (mfaRequired) does not, since nothing was actually proven wrong yet.
public static class LoginEndpoint
{
    public static void MapLoginEndpoint(this WebApplication app)
    {
        app.MapPost("/api/login", async (
            IConfiguration configuration,
            IUserService userService,
            IUserSessionService sessionService,
            PlatformDbContext db,
            HttpContext httpContext,
            LoginRequest request,
            CancellationToken cancellationToken) =>
        {
            var user = await userService.FindByEmail(request.Email, cancellationToken);
            if (user is null || !user.IsActive)
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);

            if (user.IsLockedOut())
                return Results.Json(new { error = "Too many failed attempts. Try again in a few minutes." }, statusCode: StatusCodes.Status429TooManyRequests);

            if (!userService.VerifyPassword(user, request.Password))
            {
                user.RecordFailedLogin();
                await db.SaveChangesAsync(cancellationToken);
                return Results.Json(new { error = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);
            }

            if (user.MfaEnabled)
            {
                if (string.IsNullOrWhiteSpace(request.Code))
                    return Results.Ok(new { mfaRequired = true });

                if (!await userService.VerifyMfaCode(user, request.Code, cancellationToken))
                {
                    user.RecordFailedLogin();
                    await db.SaveChangesAsync(cancellationToken);
                    return Results.Json(new { error = "Invalid authentication code." }, statusCode: StatusCodes.Status401Unauthorized);
                }
            }

            user.RecordSuccessfulLogin();
            await db.SaveChangesAsync(cancellationToken);

            var session = await sessionService.Create(
                user.OrganisationId, user.Id,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var branchIds = user.GetAllowedBranchIds();
            var claimsList = new List<Claim>
            {
                new("tid", user.OrganisationId.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new("sid", session.Id.ToString())
            };
            if (branchIds.Count > 0)
                claimsList.Add(new Claim("branch_scope", string.Join(',', branchIds)));

            var claims = claimsList;

            var token = JwtTokenIssuer.Issue(configuration, claims);
            var organisationName = await db.Organisations
                .Where(o => o.Id == user.OrganisationId)
                .Select(o => o.Name)
                .SingleAsync(cancellationToken);

            return Results.Ok(new { access_token = token, organisationId = user.OrganisationId, organisationName });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record LoginRequest(string Email, string Password, string? Code = null);
