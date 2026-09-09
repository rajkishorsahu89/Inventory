using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Subscriptions;

public record PlanDefinition(string[] ModuleCodes, string[] PermissionCodes);

// Placeholder for the real Plan/Feature catalog table §3.2 already flags as a gap
// ("Modules/Permissions are hardcoded string codes today, not a real catalog").
// Consolidates what used to be duplicated ad-hoc in DevTenantSeeder's permission
// list — one definition of "what HRMS Enterprise grants," not two.
public static class PlanCatalog
{
    public static readonly IReadOnlyDictionary<string, PlanDefinition> Plans = new Dictionary<string, PlanDefinition>
    {
        ["HRMS_ENTERPRISE"] = new PlanDefinition(
            ModuleCodes: ["HR"],
            PermissionCodes:
            [
                "Employee.Create", "Employee.View", "Employee.LinkUser",
                "Attendance.CheckIn", "Attendance.View",
                "Leave.Request", "Leave.Approve", "Leave.View",
                "ESS.View", "ESS.CheckIn", "ESS.RequestLeave"
            ])
    };

    public static PlanDefinition Get(string planCode)
        => Plans.TryGetValue(planCode, out var plan)
            ? plan
            : throw new DomainException($"Unknown plan code '{planCode}'.");
}
