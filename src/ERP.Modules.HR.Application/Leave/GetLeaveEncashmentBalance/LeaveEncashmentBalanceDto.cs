namespace ERP.Modules.HR.Application.Leave.GetLeaveEncashmentBalance;

// EligibleDays = remaining leave balance that can be encashed (Earned leave only
// by convention — Payroll's encashment calculation compares against the "Earned"
// code, see LeavePolicy.cs comment). EstimatedAmount is null until salary data is
// wired — the payroll integration sets the per-day rate from the employee's basic.
public record LeaveEncashmentBalanceDto(
    string LeaveType,
    int RemainingDays,
    int EligibleDays,
    decimal? EstimatedAmount);
