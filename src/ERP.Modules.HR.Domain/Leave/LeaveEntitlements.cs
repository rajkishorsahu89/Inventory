namespace ERP.Modules.HR.Domain.Leave;

// Fixed default annual entitlement per leave type, same for every organisation —
// a placeholder for a real, per-org-configurable leave policy (same simplification
// §3.2 already flags for Modules/Permissions: hardcoded today, not a real catalog).
// Enforced in RequestLeaveCommandHandler; not itself aware of any employee's usage.
public static class LeaveEntitlements
{
    public static readonly IReadOnlyDictionary<LeaveType, int> AnnualDays = new Dictionary<LeaveType, int>
    {
        [LeaveType.Casual] = 12,
        [LeaveType.Sick] = 12,
        [LeaveType.Earned] = 15
    };
}
