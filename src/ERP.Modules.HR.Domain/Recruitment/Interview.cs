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
    public string? RoundLabel { get; private set; }
    public DateTimeOffset ScheduledAt { get; private set; }
    public string? Notes { get; private set; }
    public string CandidateStatus { get; private set; } = "Pending";
    public int? Rating { get; private set; }
    public int? TechnicalRating { get; private set; }
    public int? CommunicationRating { get; private set; }
    public int? ProblemSolvingRating { get; private set; }
    public int? CultureFitRating { get; private set; }
    public string? Feedback { get; private set; }
    public DateTimeOffset? FeedbackSubmittedAt { get; private set; }

    private Interview()
    {
        // EF Core
    }

    public static Interview Schedule(Guid tenantId, Guid jobApplicationId, Guid interviewerEmployeeId, DateTimeOffset scheduledAt, string? roundLabel, string? notes)
    {
        return new Interview
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JobApplicationId = jobApplicationId,
            InterviewerEmployeeId = interviewerEmployeeId,
            RoundLabel = roundLabel,
            ScheduledAt = scheduledAt,
            Notes = notes
        };
    }

    public void AcceptByCandidate()
    {
        if (CandidateStatus == "Declined")
            throw new DomainException("This interview has already been declined.");
        CandidateStatus = "Accepted";
    }

    public void DeclineByCandidate()
    {
        if (CandidateStatus == "Accepted")
            throw new DomainException("This interview has already been accepted.");
        CandidateStatus = "Declined";
    }

    // Feedback can be submitted once and, same as everything else in this MVP,
    // isn't revisable after the fact — resubmitting is a DomainException, not a
    // silent overwrite, so a rating can't quietly change after the fact.
    public void SubmitFeedback(int rating, string feedback, int? technicalRating, int? communicationRating, int? problemSolvingRating, int? cultureFitRating)
    {
        if (FeedbackSubmittedAt is not null)
            throw new DomainException("Feedback has already been submitted for this interview.");
        if (rating is < 1 or > 5)
            throw new DomainException("Rating must be between 1 and 5.");
        if (string.IsNullOrWhiteSpace(feedback))
            throw new DomainException("Feedback is required.");
        if (technicalRating is < 1 or > 5)
            throw new DomainException("Technical rating must be between 1 and 5.");
        if (communicationRating is < 1 or > 5)
            throw new DomainException("Communication rating must be between 1 and 5.");
        if (problemSolvingRating is < 1 or > 5)
            throw new DomainException("Problem solving rating must be between 1 and 5.");
        if (cultureFitRating is < 1 or > 5)
            throw new DomainException("Culture fit rating must be between 1 and 5.");

        Rating = rating;
        TechnicalRating = technicalRating;
        CommunicationRating = communicationRating;
        ProblemSolvingRating = problemSolvingRating;
        CultureFitRating = cultureFitRating;
        Feedback = feedback;
        FeedbackSubmittedAt = DateTimeOffset.UtcNow;
    }
}
