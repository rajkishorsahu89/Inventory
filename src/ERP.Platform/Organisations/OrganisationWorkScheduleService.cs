using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationWorkScheduleService : IOrganisationWorkScheduleService
{
    private readonly PlatformDbContext _db;

    public OrganisationWorkScheduleService(PlatformDbContext db) => _db = db;

    public async Task<OrganisationWorkScheduleDto> Get(Guid organisationId, CancellationToken cancellationToken)
    {
        var org = await _db.Organisations
            .Where(o => o.Id == organisationId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        return new OrganisationWorkScheduleDto(org.GetWorkingDays());
    }

    public async Task Update(Guid organisationId, IReadOnlyList<int> workingDays, CancellationToken cancellationToken)
    {
        var org = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        org.SetWorkingDays(workingDays);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
