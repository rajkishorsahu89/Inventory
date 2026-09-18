namespace ERP.Platform.Authorization;

// Opts an action/controller out of MfaEnforcementFilter — the self-service
// security surface (MeController's MFA endpoints, AccountController's
// change-password/sessions) has to stay reachable for a user to actually comply
// with the org's MFA requirement in the first place.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AllowWithoutMfaAttribute : Attribute
{
}
