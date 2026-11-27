using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Projects;

public class Project : Entity
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;
    public ProjectStatus Status { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public decimal? Budget { get; private set; }
    public Guid? OwnerId { get; private set; }
    public Guid? ContractId { get; private set; }
    public Guid? SalesOrderId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<ProjectMember> _members = new();
    public IReadOnlyList<ProjectMember> Members => _members.AsReadOnly();

    private Project() { }

    public static Project Create(
        Guid tenantId, string name, string description, ProjectStatus status,
        DateOnly startDate, DateOnly? endDate, decimal? budget, Guid? ownerId,
        Guid? contractId = null, Guid? salesOrderId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Project name is required.");

        return new Project
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Description = description,
            Status = status,
            StartDate = startDate,
            EndDate = endDate,
            Budget = budget,
            OwnerId = ownerId,
            ContractId = contractId,
            SalesOrderId = salesOrderId,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string name, string description, ProjectStatus status,
        DateOnly startDate, DateOnly? endDate, decimal? budget, Guid? ownerId,
        Guid? contractId = null, Guid? salesOrderId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Project name is required.");

        Name = name;
        Description = description;
        Status = status;
        StartDate = startDate;
        EndDate = endDate;
        Budget = budget;
        OwnerId = ownerId;
        ContractId = contractId;
        SalesOrderId = salesOrderId;
    }

    public void AddMember(Guid tenantId, Guid userId)
    {
        if (_members.Any(m => m.UserId == userId))
            throw new DomainException("User is already a member of this project.");
        _members.Add(ProjectMember.Create(tenantId, Id, userId));
    }

    public void RemoveMember(Guid userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new DomainException("User is not a member of this project.");
        _members.Remove(member);
    }
}
