using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

public class ReviewTemplate : Entity
{
    public string Name { get; private set; } = null!;
    public string QuestionsJson { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private ReviewTemplate() { }

    public static ReviewTemplate Create(Guid tenantId, string name, IReadOnlyList<string> questions)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Template name is required.");
        if (questions == null || questions.Count == 0)
            throw new DomainException("At least one question is required.");

        return new ReviewTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            QuestionsJson = System.Text.Json.JsonSerializer.Serialize(questions),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public IReadOnlyList<string> GetQuestions()
        => System.Text.Json.JsonSerializer.Deserialize<List<string>>(QuestionsJson) ?? [];
}
