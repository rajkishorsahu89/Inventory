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
}
