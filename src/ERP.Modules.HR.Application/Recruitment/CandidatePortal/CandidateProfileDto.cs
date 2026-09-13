namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record CandidateProfileDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? ResumeFileName,
    DateTimeOffset CreatedAt);
