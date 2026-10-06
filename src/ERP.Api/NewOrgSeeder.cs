using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Holidays;
using ERP.Modules.HR.Domain.Shifts;
using ERP.Modules.HR.Infrastructure.Persistence;

namespace ERP.Api;

// Seeds sensible defaults for a brand-new organisation so its HR setup doesn't
// look completely empty on first login. All records are admin-editable — this is
// a starting point, not a constraint. Called once from SignupEndpoint immediately
// after the platform-level records (Org, Subscription, Roles, Admin User) are saved.
//
// Only ADD operations are issued — no reads — so the HrDbContext query filters
// (which require a resolved tenant JWT) are never evaluated and don't throw.
public class NewOrgSeeder
{
    private static readonly string[] Departments =
    [
        "Engineering", "Product", "Human Resources",
        "Finance", "Operations", "Sales", "Marketing",
    ];

    private static readonly string[] Designations =
    [
        "Director", "Senior Manager", "Manager",
        "Senior Engineer", "Engineer", "Analyst", "Associate",
    ];

    private static readonly (int Month, int Day, string Name)[] FixedHolidays =
    [
        (1,  1,  "New Year's Day"),
        (1,  26, "Republic Day"),
        (4,  14, "Dr. Ambedkar Jayanti"),
        (8,  15, "Independence Day"),
        (10, 2,  "Gandhi Jayanti"),
        (12, 25, "Christmas Day"),
    ];

    private readonly HrDbContext _db;

    public NewOrgSeeder(HrDbContext db)
    {
        _db = db;
    }

    public async Task SeedAsync(Guid organisationId, CancellationToken cancellationToken)
    {
        foreach (var name in Departments)
            _db.Departments.Add(Department.Create(organisationId, name));

        foreach (var name in Designations)
            _db.Designations.Add(Designation.Create(organisationId, name));

        _db.Shifts.Add(Shift.Create(
            organisationId,
            "General (9:00 – 18:00)",
            new TimeOnly(9, 0),
            new TimeOnly(18, 0),
            graceMinutes: 15));

        var year = DateTime.Today.Year;
        foreach (var (month, day, holidayName) in FixedHolidays)
            _db.Holidays.Add(Holiday.Create(organisationId, new DateOnly(year, month, day), holidayName));

        await _db.SaveChangesAsync(cancellationToken);
    }
}
