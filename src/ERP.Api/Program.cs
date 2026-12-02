using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ERP.Api;
using ERP.Api.Authentication;
using ERP.Api.Hubs;
using ERP.Api.Workers;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Api.Middleware;
using ERP.BuildingBlocks.Behaviors;
using ERP.Infrastructure;
using ERP.Modules.Benefits.Infrastructure;
using ERP.Modules.Crm.Infrastructure;
using ERP.Modules.Projects.Infrastructure;
using ERP.Modules.Inventory.Infrastructure;
using ERP.Modules.Purchasing.Infrastructure;
using ERP.Modules.Sales.Infrastructure;
using ERP.Modules.Quality.Infrastructure;
using ERP.Modules.Finance.Infrastructure;
using ERP.Modules.Production.Infrastructure;
using ERP.Modules.Assets.Infrastructure;
using ERP.Modules.Pos.Infrastructure;
using ERP.Modules.Contracts.Infrastructure;
using ERP.Modules.Maintenance.Infrastructure;
using ERP.Modules.Reports.Infrastructure;
using ERP.Modules.Subscriptions.Infrastructure;
using ERP.Modules.CustomFields.Infrastructure;
using ERP.Modules.Workflows.Infrastructure;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Modules.Contracts.Infrastructure.Persistence;
using ERP.Modules.Maintenance.Infrastructure.Persistence;
using ERP.Modules.Reports.Infrastructure.Persistence;
using ERP.Modules.Subscriptions.Infrastructure.Persistence;
using ERP.Modules.CustomFields.Infrastructure.Persistence;
using ERP.Modules.Workflows.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Purchasing.Infrastructure.Persistence;
using ERP.Modules.Sales.Infrastructure.Persistence;
using ERP.Modules.Projects.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Assets.Infrastructure.Persistence;
using ERP.Modules.Production.Infrastructure.Persistence;
using ERP.Modules.Pos.Infrastructure.Persistence;
using ERP.Modules.Quality.Infrastructure.Persistence;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Modules.Payroll.Infrastructure.Persistence;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using ERP.Modules.HR.Infrastructure;
using ERP.Modules.Payroll.Infrastructure;
using ERP.Modules.PlatformAdmin.Infrastructure;
using ERP.Modules.Tax.Infrastructure;
using ERP.Platform;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using QuestPDF.Infrastructure;

// Free for this project under QuestPDF's Community license (organisations under
// $1M USD annual revenue) — see https://www.questpdf.com/license/.
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Load *.local.json overrides (gitignored — safe for API keys and local secrets)
builder.Configuration.AddJsonFile(
    $"appsettings.{builder.Environment.EnvironmentName}.local.json",
    optional: true,
    reloadOnChange: true);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ERP.Platform.Authorization.MfaEnforcementFilter>();
        options.Filters.Add<ERP.Platform.Authorization.PasswordChangeEnforcementFilter>();
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddSignalR().AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Primary auth mechanism: JWT Bearer (§6.6 of the architecture plan), uniform
// regardless of issuer. Configured here against a symmetric dev-signing key as the
// self-managed fallback; swap to Authority-based validation against Microsoft Entra
// External ID for production without touching any controller or handler.
//
// Two distinct schemes, not one: the default ("Bearer") scheme is for customer-org
// users (§3.7 signup/login), the "AdminAuth" scheme is for platform staff (§10.2) —
// each validates against its own signing key/audience (Jwt / AdminJwt config
// sections), so a token issued for one can never satisfy [Authorize] gated to the
// other, however either token's claims happen to be shaped. Admin controllers
// opt into AdminAuth explicitly via [Authorize(AuthenticationSchemes = "AdminAuth")].
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Without this, ASP.NET Core silently remaps well-known short claim names
        // (e.g. "tid" -> the long Microsoft "tenantid" URI) via a legacy inbound
        // claim map, so a filter reading "tid" would never find it. Disabled so the
        // claims a token is issued with (§6.6) are exactly what's read back.
        options.MapInboundClaims = false;

        var jwt = builder.Configuration.GetSection("Jwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!)),
            ValidateLifetime = true
        };

        // Default-scheme tokens carry a "sid" claim (see LoginEndpoint/SignupEndpoint/
        // DevTokenEndpoint) identifying the UserSession row they were issued for —
        // checked live on every request so a session revoked from the "active
        // sessions" UI (AccountController) stops working immediately rather than
        // waiting out the token's own 1-hour expiry. Not applied to AdminAuth or
        // CandidateAuth: those are separate, smaller-blast-radius audiences and
        // "view/revoke my sessions" is specifically an end-user self-service concept.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // SignalR passes the token as a query-string param since WebSocket
                // connections cannot set Authorization headers.
                var token = context.Request.Query["access_token"].FirstOrDefault();
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = token;
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var sessionId = context.Principal?.FindFirst("sid")?.Value;
                if (!Guid.TryParse(sessionId, out var sid))
                {
                    context.Fail("Missing session.");
                    return;
                }

                var sessionService = context.HttpContext.RequestServices.GetRequiredService<ERP.Platform.Sessions.IUserSessionService>();
                var active = await sessionService.TouchIfActive(sid, context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("Session has been revoked.");
            }
        };
    })
    .AddJwtBearer("AdminAuth", options =>
    {
        options.MapInboundClaims = false;

        var adminJwt = builder.Configuration.GetSection("AdminJwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = adminJwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = adminJwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(adminJwt["SigningKey"]!)),
            ValidateLifetime = true
        };

        // Same live-session check as the default scheme above (see its Events
        // comment) — staff act cross-tenant, so instant revocation matters at
        // least as much here as it does for a customer-org user.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sessionId = context.Principal?.FindFirst("sid")?.Value;
                if (!Guid.TryParse(sessionId, out var sid))
                {
                    context.Fail("Missing session.");
                    return;
                }

                var sessionService = context.HttpContext.RequestServices.GetRequiredService<ERP.Platform.Sessions.IPlatformStaffSessionService>();
                var active = await sessionService.TouchIfActive(sid, context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("Session has been revoked.");
            }
        };
    })
    // Third scheme, same reasoning as AdminAuth: a candidate's magic-link token
    // (§ careers portal) is issued under its own signing key/audience, so it
    // structurally cannot satisfy a customer-org endpoint's default [Authorize] or
    // an admin endpoint's [Authorize(AuthenticationSchemes = "AdminAuth")], and vice
    // versa. Candidates also carry no RolePermissions row, so RequirePermission
    // would just always deny them anyway — but the scheme boundary is what actually
    // enforces isolation here, not that fact.
    .AddJwtBearer("CandidateAuth", options =>
    {
        options.MapInboundClaims = false;

        var candidateJwt = builder.Configuration.GetSection("CandidateJwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = candidateJwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = candidateJwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(candidateJwt["SigningKey"]!)),
            ValidateLifetime = true
        };
    })
    // Fifth scheme: a supplier's magic-link token (supplier portal) is issued under
    // its own signing key/audience, so it structurally cannot satisfy any other
    // scheme. Suppliers carry no RolePermissions row; the scheme boundary enforces
    // isolation. The SupplierAuth JWT also carries "tid" so TenantContext (and
    // therefore all module DbContext query filters) resolve correctly.
    .AddJwtBearer("SupplierAuth", options =>
    {
        options.MapInboundClaims = false;

        var supplierJwt = builder.Configuration.GetSection("SupplierJwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = supplierJwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = supplierJwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(supplierJwt["SigningKey"]!)),
            ValidateLifetime = true
        };
    })
    // Sixth scheme: a customer's magic-link token (customer portal) is issued under
    // its own signing key/audience, mirroring SupplierAuth. Customers carry no
    // RolePermissions row; the scheme boundary enforces isolation. The CustomerAuth
    // JWT also carries "tid" so TenantContext resolves correctly.
    .AddJwtBearer("CustomerAuth", options =>
    {
        options.MapInboundClaims = false;

        var customerJwt = builder.Configuration.GetSection("CustomerJwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = customerJwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = customerJwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(customerJwt["SigningKey"]!)),
            ValidateLifetime = true
        };
    })
    // Fourth scheme, but not JWT-shaped: a biometric device authenticates with a
    // static opaque bearer token (see DeviceTokenAuthenticationHandler and the
    // biometric-devices plan's decision 1) — unattended hardware can't do refresh
    // flows, and instant revocation needs a live DB check on every request anyway,
    // at which point a JWT buys nothing over checking a token's hash directly.
    .AddScheme<AuthenticationSchemeOptions, DeviceTokenAuthenticationHandler>("DeviceAuth", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();

// Per-IP throttle on the credential-guessing surface (login only — not every
// endpoint, this is specifically about brute force against a password/TOTP code).
// Framework-native (Microsoft.AspNetCore.RateLimiting, built in since .NET 7), no
// new package. Complements, not replaces, the per-account lockout on User/
// PlatformStaffUser (RecordFailedLogin) below: this catches one IP spraying many
// different accounts, the account lockout catches many IPs targeting one account.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Credential-guessing surface: 10 req/min per IP (brute-force / spray defence).
    options.AddPolicy("AuthEndpoints", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

});

// General API surface: 300 req/min per authenticated user (falls back to IP).
// Registered as a singleton so the RateLimitHeadersMiddleware can call
// GetStatistics() on it and add X-RateLimit-* headers to every response.
const int ApiRateLimit = 300;
var apiRateLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
{
    var userId = ctx.User?.FindFirst("sub")?.Value
              ?? ctx.User?.FindFirst("uid")?.Value;
    var key = !string.IsNullOrEmpty(userId)
        ? $"user:{userId}"
        : $"ip:{ctx.Connection.RemoteIpAddress}";

    return RateLimitPartition.GetSlidingWindowLimiter(key,
        _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = ApiRateLimit,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        });
});
builder.Services.AddSingleton<PartitionedRateLimiter<HttpContext>>(apiRateLimiter);

// Dev-only CORS for the Angular dev servers (§7) — API and frontend(s) run on
// different ports/origins locally: erp-web (customer-facing) on 4200, erp-admin
// (platform staff, §10.2) on 4300. Tighten to the real frontend origin(s) before
// any non-local deployment; never open this up with AllowAnyOrigin in production.
const string DevCorsPolicy = "DevCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
        policy.WithOrigins("http://localhost:4200", "http://localhost:4300")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Cross-cutting infrastructure (tenant resolution, §4) + module registrations.
// ERP.Api stays a composition root — no business logic lives here (§6.1).
// Registered once, globally — MediatR is a single shared pipeline across every
// module regardless of which module's AddMediatR call registered a given
// handler, so this makes every module's FluentValidation validators actually run
// instead of just sitting in DI unused.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddErpInfrastructure();
builder.Services.AddPlatform(builder.Configuration);
builder.Services.AddPlatformAdminModule();
builder.Services.AddHrModule(builder.Configuration);
builder.Services.AddTaxModule(builder.Configuration);
builder.Services.AddBenefitsModule(builder.Configuration);
builder.Services.AddPayrollModule(builder.Configuration);
builder.Services.AddCrmModule(builder.Configuration);
builder.Services.AddHostedService<ScheduledBroadcastWorker>();
builder.Services.AddProjectsModule(builder.Configuration);
builder.Services.AddInventoryModule(builder.Configuration);
builder.Services.AddPurchasingModule(builder.Configuration);
builder.Services.AddSalesModule(builder.Configuration);
builder.Services.AddQualityModule(builder.Configuration);
builder.Services.AddFinanceModule(builder.Configuration);
builder.Services.AddProductionModule(builder.Configuration);
builder.Services.AddAssetsModule(builder.Configuration);
builder.Services.AddPosModule(builder.Configuration);
builder.Services.AddContractsModule(builder.Configuration);
builder.Services.AddMaintenanceModule(builder.Configuration);
builder.Services.AddReportsModule(builder.Configuration);
builder.Services.AddSubscriptionsModule(builder.Configuration);
builder.Services.AddCustomFieldsModule(builder.Configuration);
builder.Services.AddWorkflowsModule(builder.Configuration);

builder.Services.AddHttpClient("Anthropic");
builder.Services.AddScoped<IConversationNotifier, SignalRConversationNotifier>();
builder.Services.AddScoped<ERP.Platform.Notifications.INotificationPusher, ERP.Api.Hubs.SignalRNotificationPusher>();
builder.Services.AddScoped<ERP.Api.NewOrgSeeder>();
builder.Services.AddScoped<ERP.Api.Documents.PayslipPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.PayslipEmailSender>();
builder.Services.AddScoped<ERP.Api.Documents.InvoicePdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.InvoiceEmailSender>();
builder.Services.AddScoped<ERP.Api.Documents.QuotationPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.SalesOrderPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.DeliveryNotePdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.CustomerStatementPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.PurchaseOrderPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.PurchaseOrderEmailSender>();
builder.Services.AddScoped<ERP.Api.Documents.AssetRegisterPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.DepreciationSchedulePdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.Form16PdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.OfferLetterPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.ContractPdfBuilder>();
builder.Services.AddScoped<ERP.Api.Documents.ContractEmailSender>();
builder.Services.AddScoped<ERP.Api.ComplianceExports.Form24QFileBuilder>();
builder.Services.AddScoped<ERP.Api.ComplianceExports.TdsChallanCsvBuilder>();
builder.Services.AddScoped<ERP.Api.ComplianceExports.PfEcrFileBuilder>();
builder.Services.AddScoped<ERP.Api.ComplianceExports.EsiReturnFileBuilder>();
builder.Services.AddScoped<ERP.Api.ComplianceExports.SalaryBankFileBuilder>();
builder.Services.AddScoped<ERP.Api.Reports.PayrollRegisterCsvBuilder>();
builder.Services.AddScoped<ERP.Api.Reports.LeaveLiabilityCsvBuilder>();
builder.Services.AddScoped<ERP.Api.Reports.ActivityLogCsvBuilder>();

var app = builder.Build();

// Apply pending EF Core migrations for all modules at startup
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    await sp.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<SalesDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<FinanceDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<PurchasingDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<ProjectsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<InventoryDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<AssetsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<ProductionDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<PosDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<QualityDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<HrDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<PayrollDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<PlatformDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<ContractsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<MaintenanceDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<ReportsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<SubscriptionsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<CustomFieldsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<WorkflowsDbContext>().Database.MigrateAsync();
}

// Security headers on every response — placed first so they are always present,
// even on 4xx/5xx short-circuits that never reach the routing middleware.
app.UseMiddleware<SecurityHeadersMiddleware>();

// Explicit UseRouting() prevents WebApplication from placing the implicit routing
// middleware at the top of the pipeline (before our custom middleware). With it here,
// the pipeline order is deterministic: routing → CORS → auth → endpoints.
app.UseRouting();

// Manual CORS middleware: must be after UseRouting (so the request is matched)
// but before UseEndpoints (so we can short-circuit OPTIONS before 405 is sent).
// Only permits localhost origins in Development — in production the registered
// DevCors policy (WithOrigins) covers only the declared frontend URLs.
if (app.Environment.IsDevelopment())
{
    app.Use(async (ctx, next) =>
    {
        var origin = ctx.Request.Headers["Origin"].FirstOrDefault() ?? "";
        if (origin.StartsWith("http://localhost:", StringComparison.Ordinal))
        {
            ctx.Response.Headers["Access-Control-Allow-Origin"] = origin;
            ctx.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, DELETE, PATCH, OPTIONS";
            ctx.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization";
            ctx.Response.Headers["Access-Control-Allow-Credentials"] = "true";
            ctx.Response.Headers["Access-Control-Expose-Headers"] = "X-RateLimit-Limit, X-RateLimit-Remaining, X-RateLimit-Reset, X-RateLimit-Policy";
            ctx.Response.Headers["Vary"] = "Origin";

            if (HttpMethods.IsOptions(ctx.Request.Method))
            {
                ctx.Response.StatusCode = StatusCodes.Status204NoContent;
                return;
            }
        }
        await next(ctx);
    });
}
else
{
    app.UseCors(DevCorsPolicy); // production: only declared origins
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapSignupEndpoint(); // real signup path (§3.7) — always available, not dev-gated
app.MapLoginEndpoint(); // real credential login for any user created via signup or an admin's Invite
app.MapAdminAuthEndpoint(); // real credential login for platform staff (§10.2), issued under the AdminAuth scheme
app.MapPasswordResetEndpoint(); // self-service "forgot password" for customer-org users, via emailed link
app.MapAdminPasswordResetEndpoint(); // same, for platform staff
app.MapPublicCareersEndpoint(); // public, unauthenticated per-org careers page and job application
app.MapCandidateAuthEndpoint(); // magic-link sign-in for the candidate portal (CandidateAuth scheme)
app.MapSupplierAuthEndpoint(); // magic-link sign-in for the supplier portal (SupplierAuth scheme)
app.MapSsoAuthEndpoint();     // OAuth2/OIDC SSO for Google + Microsoft Entra (org users)
app.MapCustomerAuthEndpoint(); // magic-link sign-in for the customer portal (CustomerAuth scheme)

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Dev token endpoint is available whenever the API is running locally (including
// published builds on localhost), not just when ASPNETCORE_ENVIRONMENT=Development.
app.MapDevTokenEndpoint();

app.UseStaticFiles();
app.UseMiddleware<ExceptionMiddleware>();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
// Enforces the per-org IP allowlist — must come after UseAuthentication/Authorization
// so the tenant claim is resolved; skips anonymous requests automatically.
app.UseMiddleware<IpAllowlistMiddleware>();
// Enforces the general API rate limit (300 req/min per user/IP) and adds
// X-RateLimit-Limit / X-RateLimit-Remaining / X-RateLimit-Reset to every response.
// Must come after UseAuthentication so User claims are available for the partition key.
app.UseMiddleware<RateLimitHeadersMiddleware>();
app.MapControllers();
app.MapHub<CrmInboxHub>("/hubs/crm-inbox");
app.MapHub<NotificationsHub>("/hubs/notifications");

app.Run();

// Top-level statements generate an internal Program class — this partial exposes
// it so WebApplicationFactory<Program> (ERP.Api.IntegrationTests) can host it.
public partial class Program;
