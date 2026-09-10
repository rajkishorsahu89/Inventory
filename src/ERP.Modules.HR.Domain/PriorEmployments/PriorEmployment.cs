using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.PriorEmployments;

// A manually-entered record of employment before this employee joined the org —
// reference data only, not used by any domain invariant (unlike EmployeeJobHistory,
// which the system records automatically for changes within this org).
public class PriorEmployment : Entity
{
    public Guid EmployeeId { get; private set; }
    public string CompanyName { get; private set; } = null!;
    public string JobTitle { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    private PriorEmployment()
    {
        // EF Core
    }

    public static PriorEmployment Add(
        Guid tenantId, Guid employeeId, string companyName, string jobTitle, DateOnly startDate, DateOnly? endDate)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            throw new DomainException("Company name is required.");
        if (string.IsNullOrWhiteSpace(jobTitle))
            throw new DomainException("Job title is required.");
        if (endDate is not null && endDate < startDate)
            throw new DomainException("End date cannot be before start date.");

        return new PriorEmployment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            CompanyName = companyName,
            JobTitle = jobTitle,
            StartDate = startDate,
            EndDate = endDate
        };
    }
}
