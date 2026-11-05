namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record CandidateInterviewDto(
    Guid Id,
    string? RoundLabel,
    string InterviewerName,
    DateTimeOffset ScheduledAt,
    string? Notes,
    string CandidateStatus);
