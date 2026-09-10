namespace ERP.BuildingBlocks.Domain;

public abstract class Entity
{
    public Guid Id { get; protected set; }
    public Guid TenantId { get; protected set; }

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
