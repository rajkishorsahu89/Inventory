using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Certifications;

// A credential an employee holds — self-reported via ESS (they know what
// certifications they have), unlike EmployeeSkill which is assessed by someone
// else. No catalog: names are free text since certifications are issued by many
// different external bodies with no realistic shared taxonomy.
public class Certification : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? IssuingOrganization { get; private set; }
    public DateOnly IssuedOn { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }

    private Certification()
    {
        // EF Core
    }

    public static Certification Add(
        Guid tenantId, Guid employeeId, string name, string? issuingOrganization, DateOnly issuedOn, DateOnly? expiresOn)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Certification name is required.");
        if (expiresOn is not null && expiresOn < issuedOn)
            throw new DomainException("Expiry date cannot be before the issue date.");

        return new Certification
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Name = name.Trim(),
            IssuingOrganization = string.IsNullOrWhiteSpace(issuingOrganization) ? null : issuingOrganization.Trim(),
            IssuedOn = issuedOn,
            ExpiresOn = expiresOn
        };
    }
}
