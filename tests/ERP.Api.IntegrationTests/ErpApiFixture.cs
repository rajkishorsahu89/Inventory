using System.Net.Http.Json;
using System.Text.Json;
using ERP.Modules.Benefits.Infrastructure.Persistence;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Modules.Payroll.Infrastructure.Persistence;
using ERP.Modules.Tax.Infrastructure.Persistence;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.IntegrationTests;

// One instance shared across every test in the "ErpApi" collection (see
// [Collection("ErpApi")] below) — migrating six DbContexts is expensive enough that
// doing it per-test would make the suite unusably slow, and it's idempotent
// (Migrate() is a no-op once the schema is current) so sharing is safe.
public class ErpApiFixture : IAsyncLifetime
{
    public ErpApiFactory Factory { get; } = new();

    public async Task InitializeAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<PlatformDbContext>().Database.MigrateAsync();
        await provider.GetRequiredService<HrDbContext>().Database.MigrateAsync();
        await provider.GetRequiredService<PayrollDbContext>().Database.MigrateAsync();
        await provider.GetRequiredService<BenefitsDbContext>().Database.MigrateAsync();
        await provider.GetRequiredService<TaxDbContext>().Database.MigrateAsync();
        await provider.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }

    // Mints a brand-new tenant + Admin user via the real dev-token endpoint (the
    // same signup path /api/signup uses under the hood — see DevTokenEndpoint) and
    // returns an HttpClient already carrying that tenant's bearer token, plus the
    // ids a test typically needs to assert against.
    public async Task<AuthenticatedClient> CreateAuthenticatedClientAsync()
    {
        var client = Factory.CreateClient();
        var response = await client.PostAsync("/api/dev/token", content: null);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("access_token").GetString()!;
        var tenantId = body.GetProperty("tenantId").GetGuid();

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return new AuthenticatedClient(client, tenantId);
    }
}

public record AuthenticatedClient(HttpClient Client, Guid TenantId);

[CollectionDefinition("ErpApi")]
public class ErpApiCollection : ICollectionFixture<ErpApiFixture>;
