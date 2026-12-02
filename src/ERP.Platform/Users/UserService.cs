using System.Security.Cryptography;
using ERP.BuildingBlocks.Domain;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Persistence;
using ERP.Platform.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Platform.Users;

public class UserService : IUserService
{
    private readonly PlatformDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplateService;
    private readonly IUserSessionService _sessionService;
    private readonly string _webBaseUrl;

    public UserService(
        PlatformDbContext db, IEmailSender emailSender, IEmailTemplateService emailTemplateService,
        IUserSessionService sessionService, IConfiguration configuration)
    {
        _db = db;
        _emailSender = emailSender;
        _emailTemplateService = emailTemplateService;
        _sessionService = sessionService;
        _webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
    }

    public Task<User?> FindByEmail(string email, CancellationToken cancellationToken)
        => _db.Users.SingleOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<User?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> RequiresMfaSetup(Guid userId, CancellationToken cancellationToken)
        => _db.Users
            .Where(u => u.Id == userId)
            .Join(_db.Organisations, u => u.OrganisationId, o => o.Id, (u, o) => new { u.MfaEnabled, o.RequireMfaForAllUsers })
            .Select(x => x.RequireMfaForAllUsers && !x.MfaEnabled)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> RequiresPasswordChange(Guid userId, CancellationToken cancellationToken)
        => _db.Users.Where(u => u.Id == userId).Select(u => u.MustChangePassword).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<UserSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken)
        => await _db.Users
            .AsNoTracking()
            .Where(u => u.OrganisationId == organisationId)
            .OrderBy(u => u.CreatedAt)
            .Join(_db.UserRoles.AsNoTracking(), u => u.Id, ur => ur.UserId, (u, ur) => new { u, ur })
            .Join(_db.Roles.AsNoTracking(), x => x.ur.RoleId, r => r.Id, (x, r) => new UserSummary(
                x.u.Id, x.u.Email, x.u.FirstName, x.u.LastName, r.Name, x.u.CreatedAt, x.u.IsActive))
            .ToListAsync(cancellationToken);

    // No single canonical "admin" role name to rely on (a tenant can grant this
    // permission to a custom role) — resolved purely via RolePermissions, same
    // check RequirePermissionFilter itself does per-request, just for every
    // matching user in the org instead of one. A user could theoretically hold the
    // permission via more than one role; Distinct() on the final projection (not
    // the id-only intermediate query) collapses that back to one row per user.
    public async Task<IReadOnlyList<UserSummary>> GetUsersWithPermission(Guid organisationId, string permissionCode, CancellationToken cancellationToken)
    {
        var roleIds = await _db.RolePermissions
            .AsNoTracking()
            .Where(rp => rp.PermissionCode == permissionCode)
            .Select(rp => rp.RoleId)
            .ToListAsync(cancellationToken);

        return await _db.Users
            .AsNoTracking()
            .Where(u => u.OrganisationId == organisationId && u.IsActive)
            .Join(_db.UserRoles.AsNoTracking(), u => u.Id, ur => ur.UserId, (u, ur) => new { u, ur })
            .Where(x => roleIds.Contains(x.ur.RoleId))
            .Join(_db.Roles.AsNoTracking(), x => x.ur.RoleId, r => r.Id, (x, r) => new UserSummary(
                x.u.Id, x.u.Email, x.u.FirstName, x.u.LastName, r.Name, x.u.CreatedAt, x.u.IsActive))
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    // Invited users are still created directly with a password set by the inviting
    // admin, not a real invite-link flow where they'd choose their own — that would
    // be a bigger change to how an account gets its first password than this pass
    // covers. What real email now buys here is at least telling the person it
    // happened, rather than them finding out only when someone tells them in person.
    public async Task<Guid> Invite(
        Guid organisationId, string email, string firstName, string lastName, string password, string roleName, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
            throw new DomainException($"A user with email '{email}' already exists.");

        var role = await _db.Roles.SingleOrDefaultAsync(r => r.OrganisationId == organisationId && r.Name == roleName, cancellationToken)
            ?? throw new DomainException($"Role '{roleName}' does not exist for this organisation.");

        var user = User.Create(Guid.NewGuid(), organisationId, normalizedEmail, firstName, lastName, PasswordHasher.Hash(password));
        _db.Users.Add(user);
        _db.UserRoles.Add(UserRole.Assign(user.Id, role.Id, organisationId));

        await _db.SaveChangesAsync(cancellationToken);

        var (subject, body) = await _emailTemplateService.Render(
            organisationId, EmailTemplateCatalog.UserInvited,
            new Dictionary<string, string> { ["FirstName"] = firstName, ["RoleName"] = roleName, ["LoginUrl"] = $"{_webBaseUrl}/login" },
            cancellationToken);
        await _emailSender.SendAsync(user.Email, subject, body, cancellationToken, context: "user.invited");

        return user.Id;
    }

    // HR's "invite on create employee" path (EmployeeInvitedEventHandler) —
    // unlike Invite above, there's no admin sitting at a form to type a password
    // in, so one is generated here and mailed to the new hire along with
    // MustChangePassword, forcing it to be replaced before the account can do
    // anything else. Returns null (rather than throwing) for an email that
    // already has a login, or a role name that doesn't exist — the employee
    // record this is reacting to was already saved before this ran, so silently
    // skipping the invite is preferable to surfacing an error for a step the
    // caller didn't directly ask for.
    public async Task<Guid?> InviteEmployee(
        Guid organisationId, string email, string firstName, string lastName, string roleName, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
            return null;

        var role = await _db.Roles.SingleOrDefaultAsync(r => r.OrganisationId == organisationId && r.Name == roleName, cancellationToken);
        if (role is null)
            return null;

        var temporaryPassword = GenerateTemporaryPassword();
        var user = User.Create(
            Guid.NewGuid(), organisationId, normalizedEmail, firstName, lastName, PasswordHasher.Hash(temporaryPassword), mustChangePassword: true);
        _db.Users.Add(user);
        _db.UserRoles.Add(UserRole.Assign(user.Id, role.Id, organisationId));

        await _db.SaveChangesAsync(cancellationToken);

        var (subject, body) = await _emailTemplateService.Render(
            organisationId, EmailTemplateCatalog.EmployeeInvited,
            new Dictionary<string, string>
            {
                ["FirstName"] = firstName, ["RoleName"] = roleName, ["LoginUrl"] = $"{_webBaseUrl}/login", ["TemporaryPassword"] = temporaryPassword,
            },
            cancellationToken);
        await _emailSender.SendAsync(user.Email, subject, body, cancellationToken, context: "employee.invited");

        return user.Id;
    }

    // Excludes visually-ambiguous characters (0/O, 1/I/l) — same reasoning as
    // TotpService's backup-code alphabet, since this one also gets read off an
    // email and typed back in by hand.
    private const string TemporaryPasswordAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
    private const int TemporaryPasswordLength = 12;

    private static string GenerateTemporaryPassword()
    {
        var bytes = RandomNumberGenerator.GetBytes(TemporaryPasswordLength);
        var chars = new char[TemporaryPasswordLength];
        for (var i = 0; i < TemporaryPasswordLength; i++)
            chars[i] = TemporaryPasswordAlphabet[bytes[i] % TemporaryPasswordAlphabet.Length];

        return new string(chars);
    }

    public bool VerifyPassword(User user, string password)
        => PasswordHasher.Verify(password, user.PasswordHash);

    public async Task<bool> ChangePassword(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (!VerifyPassword(user, currentPassword))
            return false;

        user.ChangePassword(PasswordHasher.Hash(newPassword));
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task ChangeRole(Guid organisationId, Guid userId, string roleName, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        var role = await _db.Roles.SingleOrDefaultAsync(r => r.OrganisationId == organisationId && r.Name == roleName, cancellationToken)
            ?? throw new DomainException($"Role '{roleName}' does not exist for this organisation.");

        var existing = await _db.UserRoles
            .Where(ur => ur.UserId == userId && ur.OrganisationId == organisationId)
            .ToListAsync(cancellationToken);
        _db.UserRoles.RemoveRange(existing);
        _db.UserRoles.Add(UserRole.Assign(userId, role.Id, organisationId));

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetPassword(Guid organisationId, Guid userId, string newPassword, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        user.ChangePassword(PasswordHasher.Hash(newPassword));
        await _db.SaveChangesAsync(cancellationToken);

        var (subject, body) = await _emailTemplateService.Render(
            organisationId, EmailTemplateCatalog.PasswordAdminReset, new Dictionary<string, string>(), cancellationToken);
        await _emailSender.SendAsync(user.Email, subject, body, cancellationToken, context: "user.password_reset_by_admin");
    }

    public async Task Deactivate(Guid organisationId, Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        user.Deactivate();
        await _db.SaveChangesAsync(cancellationToken);

        // currentSessionId: null excludes nothing, so every active session for this
        // user is revoked — they're being locked out entirely, not just signed out
        // of other devices the way a self-service "sign out everywhere" would be.
        await _sessionService.RevokeAllOthers(userId, currentSessionId: null, cancellationToken);
    }

    public async Task Reactivate(Guid organisationId, Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        user.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetBranchScope(Guid organisationId, Guid userId, IEnumerable<Guid>? branchIds, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        user.SetBranchScope(branchIds);
        await _db.SaveChangesAsync(cancellationToken);
    }

    // Self-service "forgot password" - what actually closes the gap real email
    // exists to close. Silent on an unknown/inactive email (no enumeration oracle,
    // same discipline as LoginEndpoint) - the caller always gets the same generic
    // "check your email" response regardless of whether anything was sent.
    public async Task RequestPasswordReset(string email, CancellationToken cancellationToken)
    {
        var user = await FindByEmail(email, cancellationToken);
        if (user is null || !user.IsActive)
            return;

        var rawToken = SecureToken.Generate();
        _db.PasswordResetTokens.Add(PasswordResetToken.Create(user.Id, SecureToken.Hash(rawToken), TimeSpan.FromHours(1)));
        await _db.SaveChangesAsync(cancellationToken);

        var resetLink = $"{_webBaseUrl}/reset-password?email={Uri.EscapeDataString(user.Email)}&token={Uri.EscapeDataString(rawToken)}";
        var (subject, body) = await _emailTemplateService.Render(
            user.OrganisationId, EmailTemplateCatalog.PasswordResetRequested,
            new Dictionary<string, string> { ["ResetLink"] = resetLink }, cancellationToken);
        await _emailSender.SendAsync(user.Email, subject, body, cancellationToken, context: "user.password_reset_requested");
    }

    public async Task<bool> ResetPasswordWithToken(string email, string token, string newPassword, CancellationToken cancellationToken)
    {
        var user = await FindByEmail(email, cancellationToken);
        if (user is null)
            return false;

        var tokenHash = SecureToken.Hash(token);
        var resetToken = await _db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.TokenHash == tokenHash)
            .SingleOrDefaultAsync(cancellationToken);

        if (resetToken is null || !resetToken.IsValid())
            return false;

        resetToken.MarkUsed();
        user.ChangePassword(PasswordHasher.Hash(newPassword));
        user.RecordSuccessfulLogin(); // proving identity via email also clears any failed-attempt lockout
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(string Secret, string OtpAuthUri)> EnrollMfa(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        var secret = TotpService.GenerateSecret();
        user.BeginMfaEnrollment(secret);
        await _db.SaveChangesAsync(cancellationToken);

        return (secret, TotpService.GenerateOtpAuthUri(user.Email, secret));
    }

    public async Task<IReadOnlyList<string>?> ConfirmMfa(Guid userId, string code, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (user.MfaSecret is null || !TotpService.ValidateCode(user.MfaSecret, code))
            return null;

        user.ConfirmMfaEnrollment();
        var codes = IssueBackupCodes(userId);
        await _db.SaveChangesAsync(cancellationToken);
        return codes;
    }

    public async Task<bool> DisableMfa(Guid userId, string password, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (!VerifyPassword(user, password))
            return false;

        user.DisableMfa();
        await RemoveBackupCodes(userId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<string>> RegenerateBackupCodes(Guid userId, string password, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (!user.MfaEnabled)
            throw new DomainException("MFA is not enabled on this account.");

        if (!VerifyPassword(user, password))
            throw new DomainException("Incorrect password.");

        await RemoveBackupCodes(userId, cancellationToken);
        var codes = IssueBackupCodes(userId);
        await _db.SaveChangesAsync(cancellationToken);
        return codes;
    }

    public async Task<bool> VerifyMfaCode(User user, string code, CancellationToken cancellationToken)
    {
        if (user.MfaSecret is not null && TotpService.ValidateCode(user.MfaSecret, code))
            return true;

        // Small set per user (at most 10, see IssueBackupCodes) — cheap to load and
        // check in memory, and unavoidable since each hash has its own salt so there
        // is no way to look one up directly by the plaintext code.
        var unusedCodes = await _db.MfaBackupCodes
            .Where(c => c.UserId == user.Id && !c.Used)
            .ToListAsync(cancellationToken);

        var normalizedCode = TotpService.NormalizeBackupCode(code);
        var match = unusedCodes.FirstOrDefault(c => PasswordHasher.Verify(normalizedCode, c.CodeHash));
        if (match is null)
            return false;

        match.MarkUsed();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private const int BackupCodeCount = 10;

    private List<string> IssueBackupCodes(Guid userId)
    {
        var codes = new List<string>(BackupCodeCount);
        for (var i = 0; i < BackupCodeCount; i++)
        {
            var code = TotpService.GenerateBackupCode();
            codes.Add(code);
            _db.MfaBackupCodes.Add(MfaBackupCode.Create(userId, PasswordHasher.Hash(TotpService.NormalizeBackupCode(code))));
        }

        return codes;
    }

    private async Task RemoveBackupCodes(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await _db.MfaBackupCodes.Where(c => c.UserId == userId).ToListAsync(cancellationToken);
        _db.MfaBackupCodes.RemoveRange(existing);
    }
}
