namespace ERP.Platform.Users;

public record UserSummary(Guid Id, string Email, string FirstName, string LastName, string RoleName, DateTime CreatedAt, bool IsActive);
