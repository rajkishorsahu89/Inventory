using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

// A person in the talent pool — created once and reusable across multiple
// JobApplications (a candidate can apply to more than one posting). Resume is a
// single opaque StorageKey directly on the entity rather than a documents
// collection like EmployeeDocument — a candidate realistically has exactly one
// current resume, not an arbitrary set of files.
public class Candidate : Entity
{
    public const long MaxResumeSizeBytes = 10 * 1024 * 1024;

    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string? ResumeStorageKey { get; private set; }
    public string? ResumeFileName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Candidate()
    {
        // EF Core
    }

    public static Candidate Create(Guid tenantId, string firstName, string lastName, string email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Candidate name is required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Candidate email is required.");

        return new Candidate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FirstName = firstName,
            LastName = lastName,
            // Same normalization as User.Create — email is this candidate's login
            // identity for the portal's magic-link flow, not just a contact field,
            // so "Jane@x.com" and "jane@x.com" must resolve to one record, not two.
            Email = email.Trim().ToLowerInvariant(),
            Phone = phone,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    // Email is deliberately not updatable here — it is the candidate's login
    // identity for the portal's magic-link flow, not just a contact field.
    public void UpdateProfile(string firstName, string lastName, string? phone)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Candidate name is required.");

        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
    }

    public void AttachResume(string storageKey, string fileName)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new DomainException("Storage key is required.");

        ResumeStorageKey = storageKey;
        ResumeFileName = fileName.Length > 255 ? fileName[..255] : fileName;
    }
}
