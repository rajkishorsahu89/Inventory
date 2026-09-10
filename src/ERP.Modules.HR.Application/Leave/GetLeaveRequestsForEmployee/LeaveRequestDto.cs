namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    string Status,
    DateTime RequestedAt);
