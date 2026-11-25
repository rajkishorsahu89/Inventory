namespace ERP.Modules.Crm.Domain.AudienceSegments;

public class AudienceSegmentMember
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid SegmentId { get; private set; }
    public Guid? ContactId { get; private set; }
    public string Phone { get; private set; } = null!;
    public string ContactName { get; private set; } = null!;

    private AudienceSegmentMember() { }

    public static AudienceSegmentMember Create(Guid tenantId, Guid segmentId, string phone, string contactName, Guid? contactId = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SegmentId = segmentId,
            Phone = phone.Trim(),
            ContactName = contactName.Trim(),
            ContactId = contactId,
        };
}
