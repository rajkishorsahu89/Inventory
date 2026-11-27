namespace ERP.Modules.HR.Application.Assets;

public record AssetDto(
    Guid Id,
    string AssetTag,
    string Name,
    string Category,
    string? SerialNumber,
    string Condition,
    string Status,
    Guid? CurrentEmployeeId,
    string? CurrentEmployeeName,
    DateTimeOffset? IssuedAt,
    DateTimeOffset? AcknowledgedAt,
    DateTimeOffset CreatedAt);
