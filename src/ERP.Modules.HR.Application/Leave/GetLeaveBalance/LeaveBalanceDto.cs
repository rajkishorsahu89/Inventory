namespace ERP.Modules.HR.Application.Leave.GetLeaveBalance;

public record LeaveBalanceDto(string LeaveType, int Entitlement, int CarriedForward, int Used, int Remaining);
