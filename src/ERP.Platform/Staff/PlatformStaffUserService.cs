using ERP.BuildingBlocks.Domain;
using ERP.Platform.Email;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Platform.Staff;

public class PlatformStaffUserService : IPlatformStaffUserService
{
    private readonly PlatformDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly string _adminBaseUrl;

    public PlatformStaffUserService(PlatformDbContext db, IEmailSender emailSender, IConfiguration configuration)
    {
        _db = db;
        _emailSender = emailSender;
        _adminBaseUrl = configuration["Frontend:AdminBaseUrl"] ?? "http://localhost:4300";
    }

    public Task<PlatformStaffUser?> FindByEmail(string email, CancellationToken cancellationToken)
        => _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<PlatformStaffUser?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PlatformStaffUserSummary>> GetAll(CancellationToken cancellationToken)
        => await _db.PlatformStaffUsers
            .AsNoTracking()
            .OrderBy(u => u.CreatedAt)
            .Select(u => new PlatformStaffUserSummary(u.Id, u.Email, u.FirstName, u.LastName, u.CreatedAt, u.IsActive, u.Role))
            .ToListAsync(cancellationToken);

    public async Task<Guid> Create(string email, string firstName, string lastName, string password, StaffRole role, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await _db.PlatformStaffUsers.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
            throw new DomainException($"A platform staff user with email '{email}' already exists.");

        var user = PlatformStaffUser.Create(Guid.NewGuid(), normalizedEmail, firstName, lastName, PasswordHasher.Hash(password), role);
        _db.PlatformStaffUsers.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        await _emailSender.SendAsync(
            user.Email,
            "You've been added as AdvancedERP platform staff",
            $"<p>Hi {firstName},</p><p>You've been given platform staff access to AdvancedERP's Admin Portal. " +
            $"Sign in at <a href=\"{_adminBaseUrl}/login\">{_adminBaseUrl}/login</a> with this email address and the password you were given.</p>",
            cancellationToken, context: "platform_staff.invited");

        return user.Id;
    }

    public bool VerifyPassword(PlatformStaffUser user, string password)
        => PasswordHasher.Verify(password, user.PasswordHash);

    public async Task Deactivate(Guid staffUserId, CancellationToken cancellationToken)
    {
        var user = await _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Id == staffUserId, cancellationToken)
            ?? throw new DomainException("Staff user not found.");

        user.Deactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task Reactivate(Guid staffUserId, CancellationToken cancellationToken)
    {
        var user = await _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Id == staffUserId, cancellationToken)
            ?? throw new DomainException("Staff user not found.");

        user.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ChangePassword(Guid staffUserId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Id == staffUserId, cancellationToken)
            ?? throw new DomainException("Staff user not found.");

        if (!VerifyPassword(user, currentPassword))
            return false;

        user.ChangePassword(PasswordHasher.Hash(newPassword));
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task RequestPasswordReset(string email, CancellationToken cancellationToken)
    {
        var user = await FindByEmail(email, cancellationToken);
        if (user is null || !user.IsActive)
            return;

        var rawToken = SecureToken.Generate();
        _db.StaffPasswordResetTokens.Add(StaffPasswordResetToken.Create(user.Id, SecureToken.Hash(rawToken), TimeSpan.FromHours(1)));
        await _db.SaveChangesAsync(cancellationToken);

        var resetLink = $"{_adminBaseUrl}/reset-password?email={Uri.EscapeDataString(user.Email)}&token={Uri.EscapeDataString(rawToken)}";
        await _emailSender.SendAsync(
            user.Email,
            "Reset your AdvancedERP staff password",
            $"<p>Click the link below to choose a new password. This link expires in 1 hour and can only be used once.</p>" +
            $"<p><a href=\"{resetLink}\">Reset your password</a></p>" +
            "<p>If you didn't request this, you can ignore this email.</p>",
            cancellationToken, context: "platform_staff.password_reset_requested");
    }

    public async Task<bool> ResetPasswordWithToken(string email, string token, string newPassword, CancellationToken cancellationToken)
    {
        var user = await FindByEmail(email, cancellationToken);
        if (user is null)
            return false;

        var tokenHash = SecureToken.Hash(token);
        var resetToken = await _db.StaffPasswordResetTokens
            .Where(t => t.StaffUserId == user.Id && t.TokenHash == tokenHash)
            .SingleOrDefaultAsync(cancellationToken);

        if (resetToken is null || !resetToken.IsValid())
            return false;

        resetToken.MarkUsed();
        user.ChangePassword(PasswordHasher.Hash(newPassword));
        user.RecordSuccessfulLogin();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
