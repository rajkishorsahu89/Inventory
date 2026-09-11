namespace ERP.Platform.Users;

// A self-service "forgot password" flow, now that real email exists to deliver the
// link through — the admin-assisted UsersController.ResetPassword stays too (an
// admin resetting a locked-out teammate who can't get to their own email), but this
// is what closes the actual gap: the user can now get back in without anyone else's
// help. Single-use, short-lived; the raw token only ever exists in the email link
// and the request that redeems it, never persisted (see SecureToken.Hash).
public class PasswordResetToken
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime ExpiresAt { get; private set; }
    public bool Used { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PasswordResetToken()
    {
        // EF Core
    }

    public static PasswordResetToken Create(Guid userId, string tokenHash, TimeSpan validFor)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.Add(validFor),
            Used = false,
            CreatedAt = DateTime.UtcNow
        };

    public bool IsValid() => !Used && ExpiresAt > DateTime.UtcNow;

    public void MarkUsed() => Used = true;
}
