namespace ERP.Platform.Users;

// Exposes the branch-scope restriction for the currently authenticated user.
// A null/empty AllowedBranchIds on the User record means no restriction;
// this service returns an empty list in that case to signal "see all".
public interface ICurrentUserBranchScope
{
    // Returns the set of branch IDs the current user is restricted to.
    // An empty list means no restriction (see all branches).
    IReadOnlyList<Guid> AllowedBranchIds { get; }

    bool IsRestricted { get; }
}
