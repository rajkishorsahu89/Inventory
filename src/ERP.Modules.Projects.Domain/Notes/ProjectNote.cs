using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Notes;

public class ProjectNote : Entity
{
    public Guid ProjectId { get; private set; }
    public string Text { get; private set; } = null!;
    public string AuthorName { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private ProjectNote() { }

    public static ProjectNote Create(Guid tenantId, Guid projectId, string text, string authorName)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Note text is required.");

        return new ProjectNote
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            Text = text,
            AuthorName = authorName,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Note text is required.");
        Text = text;
    }
}
