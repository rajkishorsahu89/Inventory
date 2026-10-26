using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.EmployeeNominations;

public class EmployeeNomination : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Relationship { get; private set; } = null!;
    public decimal SharePercentage { get; private set; }
    public string NominationType { get; private set; } = null!;
    public DateOnly? DateOfBirth { get; private set; }

    private EmployeeNomination() { }

    public static EmployeeNomination Add(
        Guid tenantId, Guid employeeId, string name, string relationship, decimal sharePercentage, string nominationType, DateOnly? dateOfBirth)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nominee name is required.");
        if (string.IsNullOrWhiteSpace(relationship))
            throw new DomainException("Relationship is required.");
        if (sharePercentage <= 0 || sharePercentage > 100)
            throw new DomainException("Share percentage must be between 1 and 100.");
        if (nominationType is not ("PF" or "Gratuity" or "Both"))
            throw new DomainException("Nomination type must be PF, Gratuity, or Both.");

        return new EmployeeNomination
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Name = name,
            Relationship = relationship,
            SharePercentage = sharePercentage,
            NominationType = nominationType,
            DateOfBirth = dateOfBirth
        };
    }

    public void Update(string name, string relationship, decimal sharePercentage, string nominationType, DateOnly? dateOfBirth)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nominee name is required.");
        if (sharePercentage <= 0 || sharePercentage > 100)
            throw new DomainException("Share percentage must be between 1 and 100.");
        if (nominationType is not ("PF" or "Gratuity" or "Both"))
            throw new DomainException("Nomination type must be PF, Gratuity, or Both.");

        Name = name;
        Relationship = relationship;
        SharePercentage = sharePercentage;
        NominationType = nominationType;
        DateOfBirth = dateOfBirth;
    }
}
