using System.Text;
using System.Text.Json.Serialization;
using ERP.Api;
using ERP.Api.Middleware;
using ERP.Infrastructure;
using ERP.Modules.Benefits.Infrastructure;
using ERP.Modules.Crm.Infrastructure;
using ERP.Modules.HR.Infrastructure;
using ERP.Modules.Payroll.Infrastructure;
using ERP.Modules.PlatformAdmin.Infrastructure;
using ERP.Modules.Tax.Infrastructure;
using ERP.Platform;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Primary auth mechanism: JWT Bearer (§6.6 of the architecture plan), uniform
// regardless of issuer. Configured here against a symmetric dev-signing key as the
// self-managed fallback; swap to Authority-based validation against Microsoft Entra
// External ID for production without touching any controller or handler.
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
    });
builder.Services.AddAuthorization();

// Dev-only CORS for the Angular dev server (§7) — API and frontend run on
// different ports/origins locally. Tighten to the real frontend origin(s) before
// any non-local deployment; never open this up with AllowAnyOrigin in production.
const string DevCorsPolicy = "DevCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Cross-cutting infrastructure (tenant resolution, §4) + module registrations.
// ERP.Api stays a composition root — no business logic lives here (§6.1).
builder.Services.AddErpInfrastructure();
builder.Services.AddPlatform(builder.Configuration);
builder.Services.AddPlatformAdminModule();
builder.Services.AddHrModule(builder.Configuration);
builder.Services.AddTaxModule(builder.Configuration);
builder.Services.AddBenefitsModule(builder.Configuration);
builder.Services.AddPayrollModule(builder.Configuration);
builder.Services.AddCrmModule(builder.Configuration);

var app = builder.Build();

app.MapSignupEndpoint(); // real signup path (§3.7) — always available, not dev-gated
app.MapLoginEndpoint(); // real credential login for any user created via signup or an admin's Invite

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapDevTokenEndpoint(); // local-only JWT issuer so the API is testable without a real IdP
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
    app.UseCors(DevCorsPolicy);

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
