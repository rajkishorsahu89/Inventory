namespace ERP.Platform.Authorization;

public record RoleSummary(Guid Id, string Name, IReadOnlyList<string> PermissionCodes);
