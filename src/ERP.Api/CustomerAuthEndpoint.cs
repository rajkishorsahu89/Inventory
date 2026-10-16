using System.Security.Claims;
using ERP.Modules.Sales.Application;
using ERP.Modules.Sales.Infrastructure.Persistence;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// Magic-link sign-in for the customer portal — mirrors SupplierAuthEndpoint
// exactly (SecureToken, generic response to prevent email enumeration, same
// rate-limit policy). Unauthenticated, so talks to SalesDbContext directly
// via IgnoreQueryFilters() plus an explicit tenantId predicate.
public static class CustomerAuthEndpoint
{
    public static void MapCustomerAuthEndpoint(this WebApplication app)
    {
        app.MapPost("/api/public/customers/{organisationId:guid}/login/request", async (
            Guid organisationId,
            CustomerLoginRequestBody request,
            PlatformDbContext platformDb,
            SalesDbContext salesDb,
            IEntitlementService entitlementService,
            IEmailSender emailSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            const string genericMessage = "If that email is registered as a customer, we've sent a sign-in link.";

            var org = await platformDb.Organisations
                .FirstOrDefaultAsync(o => o.Id == organisationId, cancellationToken);
            if (org is null)
                return Results.Ok(new { message = genericMessage });

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var customer = await salesDb.Customers.IgnoreQueryFilters()
                .SingleOrDefaultAsync(c => c.TenantId == organisationId && c.Email == normalizedEmail && c.IsActive, cancellationToken);
            if (customer is null)
                return Results.Ok(new { message = genericMessage });

            var rawToken = SecureToken.Generate();
            salesDb.CustomerLoginTokens.Add(
                CustomerLoginToken.Create(organisationId, customer.Id, SecureToken.Hash(rawToken), TimeSpan.FromMinutes(15)));
            await salesDb.SaveChangesAsync(cancellationToken);

            var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
            var signInLink = $"{webBaseUrl}/customers/{organisationId}/login/verify?token={Uri.EscapeDataString(rawToken)}";
            await emailSender.SendAsync(
                customer.Email!,
                $"Sign in to {org.Name} Customer Portal",
                $"<p>Click the link below to sign in to your customer portal. This link expires in 15 minutes and can only be used once.</p>" +
                $"<p><a href=\"{signInLink}\">Sign in to {org.Name} Customer Portal</a></p>" +
                "<p>If you didn't request this, you can ignore this email.</p>",
                cancellationToken, context: "sales.customer_magic_link");

            return Results.Ok(new { message = genericMessage });
        }).RequireRateLimiting("AuthEndpoints");

        app.MapPost("/api/public/customers/{organisationId:guid}/login/verify", async (
            Guid organisationId,
            CustomerLoginVerifyBody request,
            SalesDbContext salesDb,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var tokenHash = SecureToken.Hash(request.Token);
            var loginToken = await salesDb.CustomerLoginTokens.IgnoreQueryFilters()
                .SingleOrDefaultAsync(t => t.TenantId == organisationId && t.TokenHash == tokenHash, cancellationToken);
            if (loginToken is null || !loginToken.IsValid())
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var customer = await salesDb.Customers.IgnoreQueryFilters()
                .SingleOrDefaultAsync(c => c.TenantId == organisationId && c.Id == loginToken.CustomerId, cancellationToken);
            if (customer is null)
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            loginToken.MarkUsed();
            await salesDb.SaveChangesAsync(cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim("customer_id", customer.Id.ToString())
            };
            var token = JwtTokenIssuer.Issue(configuration, claims, "CustomerJwt");

            return Results.Ok(new { access_token = token, customerId = customer.Id, customerName = customer.Name });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record CustomerLoginRequestBody(string Email);
public record CustomerLoginVerifyBody(string Token);
