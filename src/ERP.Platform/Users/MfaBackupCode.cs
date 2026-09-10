namespace ERP.Platform.Users;

// One-time recovery codes issued alongside TOTP enrollment (§6.6) — without these,
// losing the authenticator device permanently locks the account out, since there's
// no email-based reset flow to fall back on (this repo has no email infrastructure
// at all — see UserService.Invite's comment on the same gap). Hashed with the same
// PasswordHasher as the account password, not stored or shown again after
// generation; each is single-use.
public class MfaBackupCode
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string CodeHash { get; private set; } = null!;
    public bool Used { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private MfaBackupCode()
    {
        // EF Core
    }

    public static MfaBackupCode Create(Guid userId, string codeHash)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CodeHash = codeHash,
            Used = false,
            CreatedAt = DateTime.UtcNow
        };

    public void MarkUsed()
    {
        Used = true;
        UsedAt = DateTime.UtcNow;
    }
}
