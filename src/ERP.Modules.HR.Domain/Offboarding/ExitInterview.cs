using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Offboarding;

// A structured record of a departing employee's exit interview — one per
// employee, recorded once (no edits after the fact, same as a submitted
// PerformanceReview), attached to the offboarding flow rather than being its own
// checklist item since it captures why someone left, not just that a task ran.
public class ExitInterview : Entity
{
    public Guid EmployeeId { get; private set; }
    public ExitReason Reason { get; private set; }
    public string Feedback { get; private set; } = null!;
    public bool RehireEligible { get; private set; }
    public ExitSentiment Sentiment { get; private set; }
    public Guid ConductedByUserId { get; private set; }
    public DateTimeOffset ConductedAt { get; private set; }

    private ExitInterview()
    {
        // EF Core
    }

    public static ExitInterview Record(
        Guid tenantId, Guid employeeId, ExitReason reason, string feedback,
        bool rehireEligible, ExitSentiment sentiment, Guid conductedByUserId)
    {
        if (string.IsNullOrWhiteSpace(feedback))
            throw new DomainException("Feedback is required.");

        return new ExitInterview
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Reason = reason,
            Feedback = feedback.Trim(),
            RehireEligible = rehireEligible,
            Sentiment = sentiment,
            ConductedByUserId = conductedByUserId,
            ConductedAt = DateTimeOffset.UtcNow
        };
    }
}
