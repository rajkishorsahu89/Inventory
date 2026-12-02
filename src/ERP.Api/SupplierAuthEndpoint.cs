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

// Magic-link sign-in for the supplier portal.
// New global endpoints (no orgId in route) are the primary path — the supplier
// just enters their email; the backend resolves which org(s) they belong to.
// Legacy org-scoped endpoints are kept so any in-flight magic links still work.
public static class SupplierAuthEndpoint
{
    private static string ToOrgSlug(string name)
        => System.Text.RegularExpressions.Regex
            .Replace(name.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-")
            .Trim('-');

    public static void MapSupplierAuthEndpoint(this WebApplication app)
    {
        // ── Global login request (no orgId required) ─────────────────────────
        // Finds all tenants where this email is an active supplier.
        // • One match  → sends magic link immediately.
        // • Many matches → returns org list so the frontend can show a picker;
        //   caller then POSTs again with orgId to send the link for that org.
        app.MapPost("/api/public/suppliers/login/request", async (
            SupplierLoginRequestBody request,
            PlatformDbContext platformDb,
            PurchasingDbContext purchasingDb,
            IEmailSender emailSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            const string genericMessage = "If that email is registered as a supplier, we've sent a sign-in link.";

            if (string.IsNullOrWhiteSpace(request.Email))
                return Results.Ok(new { message = genericMessage });

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var matchingSuppliers = await purchasingDb.Suppliers.IgnoreQueryFilters()
                .Where(s => s.Email == normalizedEmail && s.IsActive)
                .Select(s => new { s.Id, s.TenantId, s.Name, s.Email })
                .ToListAsync(cancellationToken);

            if (matchingSuppliers.Count == 0)
                return Results.Ok(new { message = genericMessage });

            var orgIds = matchingSuppliers.Select(s => s.TenantId).ToList();
            var orgs = await platformDb.Organisations
                .Where(o => orgIds.Contains(o.Id))
                .Select(o => new { o.Id, o.Name, o.LogoUrl })
                .ToListAsync(cancellationToken);

            // Multiple orgs — return list for frontend picker; do not send email yet.
            if (orgs.Count > 1)
                return Results.Ok(new
                {
                    multipleOrgs = true,
                    orgs = orgs.Select(o => new { id = o.Id, name = o.Name, slug = ToOrgSlug(o.Name) })
                });

            // Single org — send magic link.
            var org = orgs.First();
            var supplier = matchingSuppliers.First(s => s.TenantId == org.Id);

            await SendMagicLink(purchasingDb, emailSender, configuration, cancellationToken,
                org.Id, org.Name, org.LogoUrl, supplier.Id, supplier.Email!);

            return Results.Ok(new { message = genericMessage });
        }).RequireRateLimiting("AuthEndpoints");

        // ── Org-specific login request (from multi-org picker) ───────────────
        app.MapPost("/api/public/suppliers/{organisationId:guid}/login/request", async (
            Guid organisationId,
            SupplierLoginRequestBody request,
            PlatformDbContext platformDb,
            PurchasingDbContext purchasingDb,
            IEmailSender emailSender,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            const string genericMessage = "If that email is registered as a supplier, we've sent a sign-in link.";

            var org = await platformDb.Organisations
                .Where(o => o.Id == organisationId)
                .Select(o => new { o.Id, o.Name, o.LogoUrl })
                .FirstOrDefaultAsync(cancellationToken);
            if (org is null)
                return Results.Ok(new { message = genericMessage });

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var supplier = await purchasingDb.Suppliers.IgnoreQueryFilters()
                .Where(s => s.TenantId == organisationId && s.Email == normalizedEmail && s.IsActive)
                .Select(s => new { s.Id, s.Email })
                .SingleOrDefaultAsync(cancellationToken);
            if (supplier is null)
                return Results.Ok(new { message = genericMessage });

            await SendMagicLink(purchasingDb, emailSender, configuration, cancellationToken,
                org.Id, org.Name, org.LogoUrl, supplier.Id, supplier.Email!);

            return Results.Ok(new { message = genericMessage });
        }).RequireRateLimiting("AuthEndpoints");

        // ── Global verify (token only, no orgId) ─────────────────────────────
        app.MapPost("/api/public/suppliers/login/verify", async (
            SupplierLoginVerifyBody request,
            PlatformDbContext platformDb,
            PurchasingDbContext purchasingDb,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var tokenHash = SecureToken.Hash(request.Token);
            var loginToken = await purchasingDb.SupplierLoginTokens.IgnoreQueryFilters()
                .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
            if (loginToken is null || !loginToken.IsValid())
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var supplier = await purchasingDb.Suppliers.IgnoreQueryFilters()
                .SingleOrDefaultAsync(s => s.TenantId == loginToken.TenantId && s.Id == loginToken.SupplierId, cancellationToken);
            if (supplier is null)
                return Results.Json(new { error = "This sign-in link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);

            var org = await platformDb.Organisations
                .Where(o => o.Id == loginToken.TenantId)
                .Select(o => new { o.Id, o.Name, o.LogoUrl })
                .SingleOrDefaultAsync(cancellationToken);
            if (org is null)
                return Results.Json(new { error = "Organisation not found." }, statusCode: StatusCodes.Status400BadRequest);

            loginToken.MarkUsed();
            await purchasingDb.SaveChangesAsync(cancellationToken);

            var claims = new[]
            {
                new Claim("tid", org.Id.ToString()),
                new Claim("supplier_id", supplier.Id.ToString())
            };
            var token = JwtTokenIssuer.Issue(configuration, claims, "SupplierJwt");

            return Results.Ok(new
            {
                access_token = token,
                supplierId = supplier.Id,
                supplierName = supplier.Name,
                orgName = org.Name,
                orgSlug = ToOrgSlug(org.Name),
                orgLogoUrl = org.LogoUrl,
            });
        }).RequireRateLimiting("AuthEndpoints");

        // ── Legacy org-scoped verify (keeps in-flight links working) ─────────
        app.MapPost("/api/public/suppliers/{organisationId:guid}/login/verify", async (
            Guid organisationId,
            SupplierLoginVerifyBody request,
            PlatformDbContext platformDb,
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

            var org = await platformDb.Organisations
                .Where(o => o.Id == organisationId)
                .Select(o => new { o.Id, o.Name, o.LogoUrl })
                .SingleOrDefaultAsync(cancellationToken);

            loginToken.MarkUsed();
            await purchasingDb.SaveChangesAsync(cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim("supplier_id", supplier.Id.ToString())
            };
            var token = JwtTokenIssuer.Issue(configuration, claims, "SupplierJwt");

            return Results.Ok(new
            {
                access_token = token,
                supplierId = supplier.Id,
                supplierName = supplier.Name,
                orgName = org?.Name ?? "",
                orgSlug = org is null ? organisationId.ToString() : ToOrgSlug(org.Name),
                orgLogoUrl = org?.LogoUrl,
            });
        }).RequireRateLimiting("AuthEndpoints");
    }

    private static async Task SendMagicLink(
        PurchasingDbContext purchasingDb, IEmailSender emailSender,
        IConfiguration configuration, CancellationToken ct,
        Guid orgId, string orgName, string? orgLogoUrl, Guid supplierId, string supplierEmail)
    {
        var rawToken = SecureToken.Generate();
        purchasingDb.SupplierLoginTokens.Add(
            SupplierLoginToken.Create(orgId, supplierId, SecureToken.Hash(rawToken), TimeSpan.FromMinutes(15)));
        await purchasingDb.SaveChangesAsync(ct);

        var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
        var signInLink = $"{webBaseUrl}/supplier-portal/verify?token={Uri.EscapeDataString(rawToken)}";
        await emailSender.SendAsync(
            supplierEmail,
            $"Sign in to {orgName} Supplier Portal",
            EmailTemplateCatalog.BuildMagicLinkEmail(orgName, signInLink, "supplier portal", orgLogoUrl),
            ct, context: "purchasing.supplier_magic_link");
    }
}

public record SupplierLoginRequestBody(string Email);
public record SupplierLoginVerifyBody(string Token);
