namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record JobApplicationDto(
    Guid Id,
    Guid JobPostingId,
    string JobPostingTitle,
    Guid CandidateId,
    string CandidateName,
    string CandidateEmail,
    string Stage,
    string Source,
    string? SourceDetail,
    string? Notes,
    string? RejectedReason,
    Guid? HiredEmployeeId,
    DateTimeOffset AppliedAt,
    DateTimeOffset StageUpdatedAt);
