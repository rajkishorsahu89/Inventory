using ERP.Modules.Projects.Application.Resources;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ResourceUtilisationService : IResourceUtilisationService
{
    private readonly ProjectsDbContext _db;

    public ResourceUtilisationService(ProjectsDbContext db) => _db = db;

    public async Task<ResourceUtilisationDto> GetUtilisation(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var toDt = to.ToDateTime(TimeOnly.MaxValue);

        var entries = await _db.TimeEntries
            .AsNoTracking()
            .Where(t => t.EntryDate >= fromDt && t.EntryDate <= toDt)
            .ToListAsync(ct);

        var members = entries
            .GroupBy(e => e.EmployeeName)
            .Select(g =>
            {
                var byProject = g
                    .GroupBy(e => new { e.ProjectId, e.ProjectName })
                    .Select(pg => new ProjectHoursDto(
                        pg.Key.ProjectId, pg.Key.ProjectName,
                        pg.Sum(e => e.Hours),
                        pg.Where(e => e.IsBillable).Sum(e => e.Hours)))
                    .OrderByDescending(p => p.Hours)
                    .ToList();

                return new MemberUtilisationDto(
                    g.Key,
                    g.Sum(e => e.Hours),
                    g.Where(e => e.IsBillable).Sum(e => e.Hours),
                    byProject);
            })
            .OrderByDescending(m => m.TotalHours)
            .ToList();

        return new ResourceUtilisationDto(members, from, to);
    }
}
