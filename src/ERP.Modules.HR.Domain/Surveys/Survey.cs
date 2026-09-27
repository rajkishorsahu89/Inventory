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

    // The 0-10 eNPS prompt shown to respondents — null falls back to the
    // frontend's default wording rather than duplicating it here.
    public string? Question { get; private set; }

    // Plain references (another aggregate's Id, same tenant), same pattern as
    // Employee.DepartmentId/BranchId — no EF navigation/FK, just a scalar
    // column. Both null means the whole org; either can be set independently
    // to scope who sees this survey in ESS.
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }

    // Date-only (not a timestamp) to match DateOfJoining/ProbationEndDate's
    // convention elsewhere — SurveyAutoCloseWorker closes it once this date
    // has passed, in addition to the existing manual Close() action.
    public DateOnly? ScheduledCloseDate { get; private set; }

    private Survey()
    {
        // EF Core
    }

    public static Survey Create(
        Guid tenantId, string title, string? description, Guid createdByUserId,
        string? question = null, Guid? departmentId = null, Guid? branchId = null, DateOnly? scheduledCloseDate = null)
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
            CreatedAt = DateTimeOffset.UtcNow,
            Question = string.IsNullOrWhiteSpace(question) ? null : question.Trim(),
            DepartmentId = departmentId,
            BranchId = branchId,
            ScheduledCloseDate = scheduledCloseDate
        };
    }

    // recipientUserIds is optional (defaults to none) purely so existing
    // callers/tests that don't care about notifications can keep calling
    // Publish() bare — PublishSurveyCommandHandler, the only real caller,
    // always resolves and passes the actual audience.
    public void Publish(IReadOnlyList<Guid>? recipientUserIds = null)
    {
        if (Status != SurveyStatus.Draft)
            throw new DomainException("Only a draft survey can be published.");

        Status = SurveyStatus.Published;
        PublishedAt = DateTimeOffset.UtcNow;
        Raise(new SurveyPublishedEvent(TenantId, Id, Title, recipientUserIds ?? []));
    }

    public void Close()
    {
        if (Status != SurveyStatus.Published)
            throw new DomainException("Only a published survey can be closed.");

        Status = SurveyStatus.Closed;
        ClosedAt = DateTimeOffset.UtcNow;
    }
}
