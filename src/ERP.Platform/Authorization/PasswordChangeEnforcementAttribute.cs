namespace ERP.Platform.Authorization;

// Opts an action/controller out of PasswordChangeEnforcementFilter — the
// self-service security surface (MeController, AccountController's
// change-password) has to stay reachable for a user to actually comply and
// replace their temporary password in the first place.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AllowWithoutPasswordChangeAttribute : Attribute
{
}
