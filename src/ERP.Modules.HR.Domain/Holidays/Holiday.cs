using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Holidays;

// A named non-working day, excluded (along with weekends) from leave day-counting —
// see LeaveDayCalculator. Deliberately just a date + name: no recurring/annual
// rules, no region-specific calendars — an admin adds each year's dates directly.
public class Holiday : Entity
{
    public DateOnly Date { get; private set; }
    public string Name { get; private set; } = null!;

    private Holiday()
    {
        // EF Core
    }

    public static Holiday Create(Guid tenantId, DateOnly date, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Holiday name is required.");

        return new Holiday
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Date = date,
            Name = name
        };
    }

    public void Update(DateOnly date, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Holiday name is required.");

        Date = date;
        Name = name;
    }
}
