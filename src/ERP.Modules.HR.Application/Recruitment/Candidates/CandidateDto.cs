namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record CandidateApplicationSummary(string JobPostingTitle, string Stage);

public record CandidateDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? ResumeFileName,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CandidateApplicationSummary> Applications);
