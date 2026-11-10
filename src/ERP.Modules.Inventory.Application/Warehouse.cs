namespace ERP.Modules.Inventory.Application;

public class Warehouse
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Warehouse() { }

    public static Warehouse Create(Guid tenantId, string code, string name, string? description)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Code = code.Trim().ToUpperInvariant(), Name = name.Trim(),
            Description = description?.Trim(), IsActive = true, CreatedAt = DateTime.UtcNow,
        };

    public void Update(string code, string name, string? description, bool isActive)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description?.Trim();
        IsActive = isActive;
    }
}
