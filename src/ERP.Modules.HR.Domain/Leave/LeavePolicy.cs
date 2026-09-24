using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Leave;

// A tenant-configurable leave type — replaces the old fixed LeaveType enum +
// LeaveEntitlements dictionary (§3.2-style simplification, same as TaxSlab's
// "built-in defaults until an org configures its own" pattern). Code is the stable
// identifier LeaveRequest.LeaveType stores and Payroll's leave-encashment
// calculation compares against by string — DefaultLeavePolicies seeds the built-in
// three under the exact same codes ("Casual"/"Sick"/"Earned") the app already used
// as enum names, so existing leave requests and Payroll's "Earned" comparison keep
// working unchanged whether or not a tenant has customized its policies.
public class LeavePolicy : Entity
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public int AnnualDays { get; private set; }
    public bool IsActive { get; private set; }

    // Zero (the default) means no carry-forward — a year's unused days are lost the
    // same way every tenant's balance already behaves today. A positive value caps
    // how many of last year's unused days GetLeaveBalanceQueryHandler folds into
    // this year's balance; it never lets more than that many days survive a year
    // boundary, however many actually went unused.
    public int CarryForwardLimit { get; private set; }

    private LeavePolicy()
    {
        // EF Core
    }

    public static LeavePolicy Create(Guid tenantId, string code, string name, int annualDays, int carryForwardLimit = 0)
    {
        Validate(code, name, annualDays, carryForwardLimit);

        return new LeavePolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = code.Trim(),
            Name = name.Trim(),
            AnnualDays = annualDays,
            CarryForwardLimit = carryForwardLimit,
            IsActive = true
        };
    }

    public void Update(string name, int annualDays, int carryForwardLimit)
    {
        Validate(Code, name, annualDays, carryForwardLimit);

        Name = name.Trim();
        AnnualDays = annualDays;
        CarryForwardLimit = carryForwardLimit;
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static void Validate(string code, string name, int annualDays, int carryForwardLimit)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Leave type code is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Leave type name is required.");
        if (annualDays < 0)
            throw new DomainException("Annual days cannot be negative.");
        if (carryForwardLimit < 0)
            throw new DomainException("Carry-forward limit cannot be negative.");
    }
}
