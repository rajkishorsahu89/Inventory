using Microsoft.AspNetCore.Http;

namespace ERP.Platform.Users;

// Reads the branch_scope JWT claim and parses it into a usable list. The claim
// is added at login time (LoginEndpoint) when the user has AllowedBranchIds set.
// No claim (or the value "*") means unrestricted access.
public class CurrentUserBranchScope : ICurrentUserBranchScope
{
    public IReadOnlyList<Guid> AllowedBranchIds { get; }
    public bool IsRestricted => AllowedBranchIds.Count > 0;

    public CurrentUserBranchScope(IHttpContextAccessor httpContextAccessor)
    {
        var raw = httpContextAccessor.HttpContext?.User.FindFirst("branch_scope")?.Value;
        if (string.IsNullOrWhiteSpace(raw) || raw == "*")
        {
            AllowedBranchIds = [];
            return;
        }

        AllowedBranchIds = raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
            .OfType<Guid>()
            .ToList()
            .AsReadOnly();
    }
}
