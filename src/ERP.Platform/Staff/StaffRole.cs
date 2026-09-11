namespace ERP.Platform.Staff;

// A fixed, global two-tier split — deliberately not a full customizable
// Role/RolePermission system like the customer-org one (ERP.Platform.Authorization.Role):
// there's no per-organisation scoping to justify that machinery here, staff are a
// small, internal team. SuperAdmin can do everything Support can, plus the
// sensitive actions gated by [RequireSuperAdmin] (inviting more staff, activating/
// deactivating a customer org's modules, extending a trial). If this team grows
// enough to need finer-grained permissions, the customer-org Role Permissions
// manager is the template to follow.
public enum StaffRole
{
    Support,
    SuperAdmin
}
