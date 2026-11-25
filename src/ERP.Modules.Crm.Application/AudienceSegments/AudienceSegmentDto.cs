namespace ERP.Modules.Crm.Application.AudienceSegments;

public record AudienceSegmentDto(Guid Id, string Name, string Description, int MemberCount, DateTime CreatedAt, DateTime UpdatedAt);

public record AudienceSegmentMemberDto(Guid Id, string Phone, string ContactName, Guid? ContactId);
