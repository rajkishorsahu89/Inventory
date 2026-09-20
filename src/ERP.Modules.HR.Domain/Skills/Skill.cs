using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Skills;

// A real, admin-managed record employees can be assigned to — same "not a free-
// text field" reasoning as Department/Designation/Shift.
public class Skill : Entity
{
    public string Name { get; private set; } = null!;
    public string? Category { get; private set; }

    private Skill()
    {
        // EF Core
    }

    public static Skill Create(Guid tenantId, string name, string? category)
    {
        Validate(name);

        return new Skill
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim()
        };
    }

    private static void Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Skill name is required.");
    }
}
