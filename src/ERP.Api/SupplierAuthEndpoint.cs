using System.Security.Claims;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Purchasing.Infrastructure.Persistence;
using ERP.Platform.Email;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// Magic-link sign-in for the supplier portal — mirrors CandidateAuthEndpoint
// exactly (SecureToken, generic response to prevent email enumeration, same
// rate-limit policy). Unauthenticated, so talks to PurchasingDbContext directly
// via IgnoreQueryFilters() plus an explicit tenantId predicate.
public static class SupplierAuthEndpoint
{
    public static void MapSupplierAuthEndpoint(this WebApplication app)
    {
        app.MapPost("/api/public/suppliers/{organisationId:guid}/login/request", async (
            Guid organisationId,
            SupplierLoginRequestBody request,
            PlatformDbContext platformDb,
            PurchasingDbContext purchasingDb,
            IEntitlementService entitlementService,
            IEmailSender emailSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            const string genericMessage = "If that email is registered as a supplier, we've sent a sign-in link.";

            var org = await platformDb.Organisations
                .FirstOrDefaultAsync(o => o.Id == organisationId, cancellationToken);
            if (org is null)
                return Results.Ok(new { message = genericMessage });

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var supplier = await purchasingDb.Suppliers.IgnoreQueryFilters()
                .SingleOrDefaultAsync(s => s.TenantId == organisationId && s.Email == normalizedEmail && s.IsActive, cancellationToken);
            if (supplier is null)
                return Results.Ok(new { message = genericMessage });

            var rawToken = SecureToken.Generate();
            purchasingDb.SupplierLoginTokens.Add(
                SupplierLoginToken.Create(organisationId, supplier.Id, SecureToken.Hash(rawToken), TimeSpan.FromMinutes(15)));
            await purchasingDb.SaveChangesAsync(cancellationToken);

            var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
            var signInLink = $"{webBaseUrl}/suppliers/{organisationId}/login/verify?token={Uri.EscapeDataString(rawToken)}";
            await emailSender.SendAsync(
                supplier.Email!,
                $"Sign in to {org.Name} Supplier Portal",
                $"<p>Click the link below to sign in to your supplier portal. This link expires in 15 minutes and can only be used once.</p>" +
                $"<p><a href=\"{signInLink}\">Sign in to {org.Name} Supplier Portal</a></p>" +
                "<p>If you didn't request this, you can ignore this email.</p>",
                cancellationToken, context: "purchasing.supplier_magic_link");

            return Results.Ok(new { message = genericMessage });
        }).RequireRateLimiting("AuthEndpoints");

        app.MapPost("/api/public/suppliers/{organisationId:guid}/login/verify", async (
            Guid organisationId,
            SupplierLoginVerifyBody request,
            PurchasingDbContext purchasingDb,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var tokenHash = SecureToken.Hash(request.Token);
            var loginToken = await purchasingDb.SupplierLoginTokens.IgnoreQueryFilters()
                .SingleOrDefaultAsync(t => t.TenantId == organisationId && t.TokenHash == tokenHash, cancellationToken);
            if (loginToken is null || !loginToken.IsValid())
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var supplier = await purchasingDb.Suppliers.IgnoreQueryFilters()
                .SingleOrDefaultAsync(s => s.TenantId == organisationId && s.Id == loginToken.SupplierId, cancellationToken);
            if (supplier is null)
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            loginToken.MarkUsed();
            await purchasingDb.SaveChangesAsync(cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim("supplier_id", supplier.Id.ToString())
            };
            var token = JwtTokenIssuer.Issue(configuration, claims, "SupplierJwt");

            return Results.Ok(new { access_token = token, supplierId = supplier.Id, supplierName = supplier.Name });
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record SupplierLoginRequestBody(string Email);
public record SupplierLoginVerifyBody(string Token);
