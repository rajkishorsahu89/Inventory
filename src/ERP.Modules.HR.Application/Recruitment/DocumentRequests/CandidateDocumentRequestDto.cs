namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record CandidateDocumentRequestDto(
    Guid Id,
    Guid CandidateId,
    string Title,
    string? Description,
    DateTimeOffset RequestedAt,
    string? OriginalFileName,
    DateTimeOffset? UploadedAt);
