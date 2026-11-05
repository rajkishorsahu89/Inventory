using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public record SubmitInterviewFeedbackCommand(
    Guid InterviewId,
    int Rating,
    string Feedback,
    int? TechnicalRating,
    int? CommunicationRating,
    int? ProblemSolvingRating,
    int? CultureFitRating) : IRequest;
