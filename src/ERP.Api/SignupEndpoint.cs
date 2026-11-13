using System.Security.Claims;
using ERP.BuildingBlocks.Domain;
using ERP.Platform.Email;
using ERP.Platform.Sessions;
using ERP.Platform.Subscriptions;

namespace ERP.Api;

// §3.7: real self-serve signup — Organisation + 14-day trial + the selected plan's
// modules + an Admin role, no payment method required. Unauthenticated by design
// (a new customer has no token yet). The generated OrganisationId here stands in for
// what a real identity provider would return after account creation (Entra External
// ID, §6.6 — deferred); the business logic itself (SubscriptionService.SignUp,
// including the real password-backed admin User it now creates) is real, not a
// dev-only stub.
public static class SignupEndpoint
{
    public static void MapSignupEndpoint(this WebApplication app)
    {
        app.MapPost("/api/signup", async (
            IConfiguration configuration,
            SubscriptionService subscriptionService,
            NewOrgSeeder orgSeeder,
            IEmailSender emailSender,
            IUserSessionService sessionService,
            HttpContext httpContext,
            SignUpRequest request,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
                throw new DomainException("A valid email address is required.");
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                throw new DomainException("Password must be at least 8 characters.");
            if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
                throw new DomainException("First and last name are required.");

            var organisationId = Guid.NewGuid();
            var adminUserId = Guid.NewGuid();

            await subscriptionService.SignUp(
                organisationId, adminUserId, request.OrganisationName, request.PlanCode,
                request.Email, request.Password, request.FirstName, request.LastName, cancellationToken);

            await orgSeeder.SeedAsync(organisationId, cancellationToken);

            await emailSender.SendAsync(
                request.Email,
                "Welcome to StackKit Labs | ERP Platform",
                $"<p>Hi {request.FirstName},</p><p>Your organisation \"{request.OrganisationName}\" is ready. " +
                "Your 14-day trial has started - no card required.</p>",
                cancellationToken, context: "organisation.signup_welcome");

            var session = await sessionService.Create(
                organisationId, adminUserId,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, adminUserId.ToString()),
                new Claim(ClaimTypes.Email, request.Email),
                new Claim(ClaimTypes.Name, $"{request.FirstName} {request.LastName}"),
                new Claim("sid", session.Id.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims);
            return Results.Ok(new { access_token = token, organisationId });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record SignUpRequest(string OrganisationName, string PlanCode, string Email, string Password, string FirstName, string LastName);
