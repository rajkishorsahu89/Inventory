using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.EmailSequences;

public class EmailSequence : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<EmailSequenceStep> _steps = new();
    public IReadOnlyList<EmailSequenceStep> Steps => _steps.AsReadOnly();

    private EmailSequence() { }

    public static EmailSequence Create(Guid tenantId, string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Sequence name is required.");

        return new EmailSequence
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Sequence name is required.");
        Name = name.Trim();
        Description = description?.Trim();
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public EmailSequenceStep AddStep(int dayOffset, string subject, string body)
    {
        var step = EmailSequenceStep.Create(TenantId, Id, dayOffset, subject, body);
        _steps.Add(step);
        UpdatedAt = DateTime.UtcNow;
        return step;
    }

    public void RemoveStep(Guid stepId)
    {
        var step = _steps.FirstOrDefault(s => s.Id == stepId);
        if (step is not null) _steps.Remove(step);
        UpdatedAt = DateTime.UtcNow;
    }
}
