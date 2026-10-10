using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Conversations;

public class ConversationLabel : Entity
{
    public string Name { get; private set; } = null!;
    public string Color { get; private set; } = "#6366f1";

    private ConversationLabel() { }

    public static ConversationLabel Create(Guid tenantId, string name, string color)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = name.Trim(), Color = color };

    public void Update(string name, string color)
    {
        Name = name.Trim();
        Color = color;
    }
}
