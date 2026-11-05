using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record UploadCandidateDocumentCommand(
    Guid RequestId,
    Guid CandidateId,
    string FileName,
    long FileSize,
    Stream Content) : IRequest;
