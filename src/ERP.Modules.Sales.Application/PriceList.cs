namespace ERP.Modules.Sales.Application;

public class PriceList
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<PriceListLine> _lines = [];
    public IReadOnlyList<PriceListLine> Lines => _lines.AsReadOnly();

    private PriceList() { }

    public static PriceList Create(Guid tenantId, string name, string? description)
    {
        return new PriceList
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Description = description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description, bool isActive)
    {
        Name = name;
        Description = description;
        IsActive = isActive;
    }

    public void RemoveLine(Guid productId)
    {
        var line = _lines.FirstOrDefault(l => l.ProductId == productId);
        if (line is not null) _lines.Remove(line);
    }
}

public class PriceListLine
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid PriceListId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }

    private PriceListLine() { }

    public static PriceListLine Create(Guid tenantId, Guid priceListId, Guid productId, string productName, decimal unitPrice)
    {
        return new PriceListLine
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PriceListId = priceListId,
            ProductId = productId,
            ProductName = productName,
            UnitPrice = unitPrice,
        };
    }

    public void Update(string productName, decimal unitPrice)
    {
        ProductName = productName;
        UnitPrice = unitPrice;
    }
}
