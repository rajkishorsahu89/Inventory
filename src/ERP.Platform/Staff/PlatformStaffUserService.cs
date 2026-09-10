using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Staff;

public class PlatformStaffUserService : IPlatformStaffUserService
{
    private readonly PlatformDbContext _db;

    public PlatformStaffUserService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<PlatformStaffUser?> FindByEmail(string email, CancellationToken cancellationToken)
        => _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<PlatformStaffUser?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PlatformStaffUsers.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PlatformStaffUserSummary>> GetAll(CancellationToken cancellationToken)
        => await _db.PlatformStaffUsers
            .AsNoTracking()
            .OrderBy(u => u.CreatedAt)
            .Select(u => new PlatformStaffUserSummary(u.Id, u.Email, u.FirstName, u.LastName, u.CreatedAt, u.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<Guid> Create(string email, string firstName, string lastName, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await _db.PlatformStaffUsers.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
            throw new DomainException($"A platform staff user with email '{email}' already exists.");

        var user = PlatformStaffUser.Create(Guid.NewGuid(), normalizedEmail, firstName, lastName, PasswordHasher.Hash(password));
        _db.PlatformStaffUsers.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return user.Id;
    }

    public bool VerifyPassword(PlatformStaffUser user, string password)
        => PasswordHasher.Verify(password, user.PasswordHash);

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
}
