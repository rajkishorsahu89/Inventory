namespace ERP.Modules.HR.Application.ShiftSwap;

public record ShiftSwapRequestDto(
    Guid Id,
    Guid RequestingEmployeeId,
    string RequestingEmployeeName,
    Guid TargetEmployeeId,
    string TargetEmployeeName,
    DateOnly RequestingDate,
    DateOnly TargetDate,
    string? Note,
    string Status,
    DateTime CreatedAt,
    DateTime? PeerApprovedAt,
    DateTime? ResolvedAt,
    string? RejectionReason);
