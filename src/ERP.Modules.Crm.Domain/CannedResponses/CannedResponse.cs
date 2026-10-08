using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.CannedResponses;

public class CannedResponse : Entity
{
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string? Channel { get; private set; }

    private CannedResponse() { }

    public static CannedResponse Create(Guid tenantId, string title, string body, string? channel = null)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("Body is required.");
        return new CannedResponse { Id = Guid.NewGuid(), TenantId = tenantId, Title = title.Trim(), Body = body.Trim(), Channel = channel };
    }

    public void Update(string title, string body, string? channel)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("Body is required.");
        Title = title.Trim();
        Body = body.Trim();
        Channel = channel;
    }
}
