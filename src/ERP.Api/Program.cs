using System.Text;
using ERP.Api;
using ERP.Infrastructure;
using ERP.Modules.HR.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Primary auth mechanism: JWT Bearer (§6.6 of the architecture plan), uniform
// regardless of issuer. Configured here against a symmetric dev-signing key as the
// self-managed fallback; swap to Authority-based validation against Microsoft Entra
// External ID for production without touching any controller or handler.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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

// Cross-cutting infrastructure (tenant resolution, §4) + module registrations.
// ERP.Api stays a composition root — no business logic lives here (§6.1).
builder.Services.AddErpInfrastructure();
builder.Services.AddHrModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapDevTokenEndpoint(); // local-only JWT issuer so the API is testable without a real IdP
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
