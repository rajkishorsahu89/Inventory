using ERP.BuildingBlocks.Domain;
using ERP.Platform.Authorization;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Users;

public class UserService : IUserService
{
    private readonly PlatformDbContext _db;

    public UserService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<User?> FindByEmail(string email, CancellationToken cancellationToken)
        => _db.Users.SingleOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<User?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<IReadOnlyList<UserSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken)
        => await _db.Users
            .AsNoTracking()
            .Where(u => u.OrganisationId == organisationId)
            .OrderBy(u => u.CreatedAt)
            .Join(_db.UserRoles.AsNoTracking(), u => u.Id, ur => ur.UserId, (u, ur) => new { u, ur })
            .Join(_db.Roles.AsNoTracking(), x => x.ur.RoleId, r => r.Id, (x, r) => new UserSummary(
                x.u.Id, x.u.Email, x.u.FirstName, x.u.LastName, r.Name, x.u.CreatedAt, x.u.IsActive))
            .ToListAsync(cancellationToken);

    // Invited users are created directly with a password set by the inviting admin
    // — no email-sending infrastructure exists to run a real invite-link flow, so
    // this is the honest version of "add a teammate" rather than a fake email step.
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

        return user.Id;
    }

    public bool VerifyPassword(User user, string password)
        => PasswordHasher.Verify(password, user.PasswordHash);

    public async Task<(string Secret, string OtpAuthUri)> EnrollMfa(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        var secret = TotpService.GenerateSecret();
        user.BeginMfaEnrollment(secret);
        await _db.SaveChangesAsync(cancellationToken);

        return (secret, TotpService.GenerateOtpAuthUri(user.Email, secret));
    }

    public async Task<bool> ConfirmMfa(Guid userId, string code, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (user.MfaSecret is null || !TotpService.ValidateCode(user.MfaSecret, code))
            return false;

        user.ConfirmMfaEnrollment();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DisableMfa(Guid userId, string password, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (!VerifyPassword(user, password))
            return false;

        user.DisableMfa();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
