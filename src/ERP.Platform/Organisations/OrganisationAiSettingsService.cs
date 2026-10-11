using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationAiSettingsService : IOrganisationAiSettingsService
{
    private readonly PlatformDbContext _db;

    public OrganisationAiSettingsService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<OrganisationAiSettingsDto?> Get(Guid organisationId, CancellationToken cancellationToken)
    {
        var raw = await _db.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new { o.AiEnabled, o.AiEnabledModules })
            .SingleOrDefaultAsync(cancellationToken);

        if (raw is null) return null;

        var modules = string.IsNullOrWhiteSpace(raw.AiEnabledModules)
            ? Array.Empty<string>()
            : raw.AiEnabledModules.Split(',', StringSplitOptions.RemoveEmptyEntries);

        return new OrganisationAiSettingsDto(raw.AiEnabled, modules);
    }

    public async Task Update(Guid organisationId, bool aiEnabled, IReadOnlyList<string>? enabledModules, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.SetAiEnabled(aiEnabled);
        organisation.SetAiEnabledModules(enabledModules);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
