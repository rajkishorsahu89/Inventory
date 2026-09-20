using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.EmployeeCases;

// A confidential HR case about an employee — either disciplinary (a warning, a
// PIP, a suspension raised against them) or a grievance (a complaint they
// raised, possibly about a colleague or manager named in RelatedParty). Both
// shapes are similar enough (one subject, a lifecycle, a closing resolution)
// that this is one entity distinguished by Type rather than two near-identical
// ones — the same reasoning CrmActivity was generalized under instead of adding
// a parallel LeadActivity. Gated by its own EmployeeCase.View/Manage permissions
// (not the general Employee.View/Update every other employee sub-resource
// reuses) since this is materially more sensitive than the rest of a profile.
public class EmployeeCase : Entity
{
    public Guid EmployeeId { get; private set; }
    public EmployeeCaseType Type { get; private set; }
    public string Description { get; private set; } = null!;
    public string? RelatedParty { get; private set; }
    public Guid RaisedByUserId { get; private set; }
    public EmployeeCaseStatus Status { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private EmployeeCase()
    {
        // EF Core
    }

    public static EmployeeCase Create(
        Guid tenantId, Guid employeeId, EmployeeCaseType type, string description, string? relatedParty, Guid raisedByUserId)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("A description is required.");

        return new EmployeeCase
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Type = type,
            Description = description.Trim(),
            RelatedParty = string.IsNullOrWhiteSpace(relatedParty) ? null : relatedParty.Trim(),
            RaisedByUserId = raisedByUserId,
            Status = EmployeeCaseStatus.Open,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Resolve(Guid resolvedByUserId, string resolutionNotes) => Close(EmployeeCaseStatus.Resolved, resolvedByUserId, resolutionNotes);

    public void Dismiss(Guid resolvedByUserId, string resolutionNotes) => Close(EmployeeCaseStatus.Dismissed, resolvedByUserId, resolutionNotes);

    private void Close(EmployeeCaseStatus status, Guid resolvedByUserId, string resolutionNotes)
    {
        if (Status != EmployeeCaseStatus.Open)
            throw new DomainException($"This case has already been {Status.ToString().ToLowerInvariant()}.");
        if (string.IsNullOrWhiteSpace(resolutionNotes))
            throw new DomainException("Resolution notes are required to close a case.");

        Status = status;
        ResolutionNotes = resolutionNotes.Trim();
        ResolvedByUserId = resolvedByUserId;
        ResolvedAt = DateTimeOffset.UtcNow;
    }
}
