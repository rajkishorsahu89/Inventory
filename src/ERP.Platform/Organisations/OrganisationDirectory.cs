using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationDirectory : IOrganisationDirectory
{
    private readonly PlatformDbContext _db;

    public OrganisationDirectory(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<string?> GetName(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations.Where(o => o.Id == organisationId).Select(o => o.Name).SingleOrDefaultAsync(cancellationToken);
}
