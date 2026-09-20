using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Surveys;

// A single-question eNPS-style pulse survey ("how likely are you to recommend
// this company as a place to work, 0-10") plus an optional free-text comment —
// deliberately not a general multi-question survey builder, the same "smaller,
// sufficient" scope as other recently-added features. Responses are anonymous by
// design (see SurveyResponse); this entity only tracks the survey's own
// lifecycle, never who answered it.
public class Survey : Entity
{
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public SurveyStatus Status { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    private Survey()
    {
        // EF Core
    }

    public static Survey Create(Guid tenantId, string title, string? description, Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");

        return new Survey
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Status = SurveyStatus.Draft,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Publish()
    {
        if (Status != SurveyStatus.Draft)
            throw new DomainException("Only a draft survey can be published.");

        Status = SurveyStatus.Published;
        PublishedAt = DateTimeOffset.UtcNow;
    }

    public void Close()
    {
        if (Status != SurveyStatus.Published)
            throw new DomainException("Only a published survey can be closed.");

        Status = SurveyStatus.Closed;
        ClosedAt = DateTimeOffset.UtcNow;
    }
}
