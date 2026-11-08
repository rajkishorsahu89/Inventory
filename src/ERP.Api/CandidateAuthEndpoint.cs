using System.Security.Claims;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// Magic-link sign-in for the candidate portal — no password, mirroring
// PasswordResetEndpoint's shape exactly (SecureToken, generic "if that email
// exists" response so this never doubles as an enumeration oracle, same
// AuthEndpoints rate-limit policy). Unauthenticated by necessity, so — same
// reasoning as PublicCareersEndpoint — this talks to HrDbContext directly via
// IgnoreQueryFilters() plus an explicit organisationId predicate, never through
// ITenantContext-dependent repositories.
public static class CandidateAuthEndpoint
{
    public static void MapCandidateAuthEndpoint(this WebApplication app)
    {
        app.MapPost("/api/public/careers/{orgIdOrSlug}/login/request", async (
            string orgIdOrSlug,
            CandidateLoginRequestBody request,
            PlatformDbContext platformDb,
            HrDbContext hrDb,
            IEntitlementService entitlementService,
            IEmailSender emailSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var org = await PublicCareersEndpoint.ResolveCareersOrg(orgIdOrSlug, platformDb, entitlementService, cancellationToken);
            const string genericMessage = "If that email has an application on file, we've sent a sign-in link.";
            if (org is null)
                return Results.Ok(new { message = genericMessage });

            var organisationId = org.Value.Id;
            var organisationName = org.Value.Name;

            // Candidate.Email is stored normalized (Candidate.Create) — match that here
            // too, or a candidate who types their email with different casing than they
            // applied with gets the generic "sent" response with no link actually sent.
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var candidate = await hrDb.Candidates.IgnoreQueryFilters()
                .SingleOrDefaultAsync(c => c.TenantId == organisationId && c.Email == normalizedEmail, cancellationToken);
            if (candidate is null)
                return Results.Ok(new { message = genericMessage });

            var rawToken = SecureToken.Generate();
            hrDb.CandidateLoginTokens.Add(CandidateLoginToken.Create(organisationId, candidate.Id, SecureToken.Hash(rawToken), TimeSpan.FromMinutes(15)));
            await hrDb.SaveChangesAsync(cancellationToken);

            var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
            var orgSlug = PublicCareersEndpoint.Slugify(organisationName);
            var signInLink = $"{webBaseUrl}/careers/{orgSlug}/login/verify?token={Uri.EscapeDataString(rawToken)}";
            await emailSender.SendAsync(
                candidate.Email,
                $"Sign in to your {organisationName} application",
                EmailTemplateCatalog.BuildMagicLinkEmail(organisationName, signInLink, "application portal"),
                cancellationToken, context: "recruitment.candidate_magic_link");

            return Results.Ok(new { message = genericMessage });
        }).RequireRateLimiting("AuthEndpoints");

        app.MapPost("/api/public/careers/{orgIdOrSlug}/login/verify", async (
            string orgIdOrSlug,
            CandidateLoginVerifyBody request,
            IConfiguration configuration,
            PlatformDbContext platformDb,
            HrDbContext hrDb,
            IEntitlementService entitlementService,
            CancellationToken cancellationToken) =>
        {
            var org = await PublicCareersEndpoint.ResolveCareersOrg(orgIdOrSlug, platformDb, entitlementService, cancellationToken);
            if (org is null)
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var organisationId = org.Value.Id;
            var tokenHash = SecureToken.Hash(request.Token);
            var loginToken = await hrDb.CandidateLoginTokens.IgnoreQueryFilters()
                .SingleOrDefaultAsync(t => t.TenantId == organisationId && t.TokenHash == tokenHash, cancellationToken);
            if (loginToken is null || !loginToken.IsValid())
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var candidate = await hrDb.Candidates.IgnoreQueryFilters()
                .SingleOrDefaultAsync(c => c.TenantId == organisationId && c.Id == loginToken.CandidateId, cancellationToken);
            if (candidate is null)
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            loginToken.MarkUsed();
            await hrDb.SaveChangesAsync(cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim("candidate_id", candidate.Id.ToString())
            };
            var token = JwtTokenIssuer.Issue(configuration, claims, "CandidateJwt");

            return Results.Ok(new { access_token = token, candidateId = candidate.Id, firstName = candidate.FirstName });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record CandidateLoginRequestBody(string Email);
public record CandidateLoginVerifyBody(string Token);
