namespace ERP.Modules.HR.Domain.Leave;

// Built-in leave types and their annual entitlement, used until a tenant
// configures its own LeavePolicy rows — same "defaults apply until overridden"
// shape as Tax's default tax-slab brackets. Codes are stable identifiers: Payroll's
// leave-encashment calculation compares LeaveBalanceDto.LeaveType to the literal
// string "Earned", so this code must never change.
public static class DefaultLeavePolicies
{
    public static readonly IReadOnlyList<(string Code, string Name, int AnnualDays)> Seed =
    [
        ("Casual", "Casual leave", 12),
        ("Sick", "Sick leave", 12),
        ("Earned", "Earned leave", 15)
    ];
}
