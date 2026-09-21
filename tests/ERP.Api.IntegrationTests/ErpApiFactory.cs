using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.IntegrationTests;

// Hosts the real ERP.Api app (real controllers, real MediatR handlers, real EF Core,
// real JWT auth/authorization pipeline) against a dedicated SQL Server database —
// never the interactive dev database a developer is also poking at by hand. Each
// test mints its own tenant via the real /api/dev/token endpoint (the same one
// `ng serve` + curl verification has used all session), so tests never collide with
// each other even though they share one database: every test's data lives under its
// own randomly generated tenant id.
public class ErpApiFactory : WebApplicationFactory<Program>
{
    // A separate database on the same local SQL Server Express instance as the dev
    // DB (see DbSetup for how it's created/migrated) — swapping this for a
    // CI-provided connection string later is a one-line change here, nothing else
    // in the test suite needs to know.
    public static string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("ERP_TEST_CONNECTION_STRING")
        ?? @"Server=.\SQLEXPRESS;Database=ErpDb_IntegrationTests;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development"); // /api/dev/token is only mapped in Development
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Erp"] = ConnectionString,
            });
        });
    }
}
