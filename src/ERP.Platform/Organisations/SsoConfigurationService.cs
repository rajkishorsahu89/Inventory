using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class SsoConfigurationService : ISsoConfigurationService
{
    private readonly PlatformDbContext _db;

    public SsoConfigurationService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SsoConfigurationDto>> GetForOrg(Guid organisationId, CancellationToken ct)
    {
        var configs = await _db.SsoConfigurations
            .AsNoTracking()
            .Where(c => c.OrganisationId == organisationId)
            .ToListAsync(ct);

        return configs.Select(ToDto).ToList();
    }

    public async Task<SsoConfiguration?> FindForDomain(string emailDomain, CancellationToken ct)
    {
        // Pull all enabled configs and filter in memory — the table is small
        // (at most 2 records per org) so this is fine for now.
        var all = await _db.SsoConfigurations
            .Where(c => c.IsEnabled)
            .ToListAsync(ct);

        return all.FirstOrDefault(c =>
        {
            var domains = c.GetAllowedDomainList();
            return domains.Count == 0 || domains.Contains(emailDomain, StringComparer.OrdinalIgnoreCase);
        });
    }

    public async Task<SsoConfigurationDto> Upsert(
        Guid organisationId, string provider, string clientId, string clientSecret,
        string? aadTenantId, string? allowedDomains, bool isEnabled,
        CancellationToken ct)
    {
        var existing = await _db.SsoConfigurations
            .SingleOrDefaultAsync(c => c.OrganisationId == organisationId && c.Provider == provider, ct);

        if (existing is null)
        {
            var config = SsoConfiguration.Create(organisationId, provider, clientId, clientSecret, aadTenantId, allowedDomains);
            _db.SsoConfigurations.Add(config);
            await _db.SaveChangesAsync(ct);
            return ToDto(config);
        }

        existing.Update(clientId, clientSecret, aadTenantId, allowedDomains, isEnabled);
        await _db.SaveChangesAsync(ct);
        return ToDto(existing);
    }

    public async Task Delete(Guid organisationId, string provider, CancellationToken ct)
    {
        var config = await _db.SsoConfigurations
            .SingleOrDefaultAsync(c => c.OrganisationId == organisationId && c.Provider == provider, ct)
            ?? throw new DomainException("SSO configuration not found.");

        _db.SsoConfigurations.Remove(config);
        await _db.SaveChangesAsync(ct);
    }

    // Client secret deliberately excluded from the DTO to avoid sending it to browsers.
    private static SsoConfigurationDto ToDto(SsoConfiguration c) =>
        new(c.Id, c.Provider, c.ClientId, c.AadTenantId, c.AllowedDomains, c.IsEnabled);
}
