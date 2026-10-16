using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class GstReturn : Entity
{
    public string ReturnNumber { get; private set; } = null!;
    public int Year { get; private set; }
    public int Month { get; private set; }
    public decimal OutputTax { get; private set; }
    public decimal InputTax { get; private set; }
    public decimal NetTax { get; private set; }
    public string Status { get; private set; } = "Draft";
    public DateTime? FiledAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private GstReturn() { }

    public static GstReturn Create(Guid tenantId, string returnNumber, int year, int month, decimal outputTax, decimal inputTax, decimal netTax)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ReturnNumber = returnNumber, Year = year, Month = month,
            OutputTax = outputTax, InputTax = inputTax, NetTax = netTax, Status = "Draft", CreatedAt = DateTime.UtcNow };

    public void File()
    {
        if (Status == "Draft") { Status = "Filed"; FiledAt = DateTime.UtcNow; }
    }
}
