using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

// A single scheduled round against one JobApplication — a candidate can have
// several (technical round, culture round, etc.), so this is a child record, not
// a field on JobApplication itself. Independent of JobApplication.Stage: an
// interview scheduled while the application sits in the Interview stage is still
// a meaningful historical record after the application later moves to Offer,
// Hired, or even Rejected.
public class Interview : Entity
{
    public Guid JobApplicationId { get; private set; }
    public Guid InterviewerEmployeeId { get; private set; }
    public DateTimeOffset ScheduledAt { get; private set; }
    public string? Notes { get; private set; }
    public int? Rating { get; private set; }
    public string? Feedback { get; private set; }
    public DateTimeOffset? FeedbackSubmittedAt { get; private set; }

    private Interview()
    {
        // EF Core
    }

    public static Interview Schedule(Guid tenantId, Guid jobApplicationId, Guid interviewerEmployeeId, DateTimeOffset scheduledAt, string? notes)
    {
        return new Interview
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JobApplicationId = jobApplicationId,
            InterviewerEmployeeId = interviewerEmployeeId,
            ScheduledAt = scheduledAt,
            Notes = notes
        };
    }

    // Feedback can be submitted once and, same as everything else in this MVP,
    // isn't revisable after the fact — resubmitting is a DomainException, not a
    // silent overwrite, so a rating can't quietly change after the fact.
    public void SubmitFeedback(int rating, string feedback)
    {
        if (FeedbackSubmittedAt is not null)
            throw new DomainException("Feedback has already been submitted for this interview.");
        if (rating is < 1 or > 5)
            throw new DomainException("Rating must be between 1 and 5.");
        if (string.IsNullOrWhiteSpace(feedback))
            throw new DomainException("Feedback is required.");

        Rating = rating;
        Feedback = feedback;
        FeedbackSubmittedAt = DateTimeOffset.UtcNow;
    }
}
