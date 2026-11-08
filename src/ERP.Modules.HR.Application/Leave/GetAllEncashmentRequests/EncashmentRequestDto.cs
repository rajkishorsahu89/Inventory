namespace ERP.Modules.HR.Application.Leave.GetAllEncashmentRequests;

public record EncashmentRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string LeaveType,
    int Days,
    string Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ProcessedAt);
