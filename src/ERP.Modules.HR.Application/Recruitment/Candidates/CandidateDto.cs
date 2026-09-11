namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record CandidateDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? ResumeFileName,
    DateTimeOffset CreatedAt);
