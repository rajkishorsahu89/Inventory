using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record DownloadCandidateDocumentQuery(Guid RequestId) : IRequest<CandidateDocumentDownload?>;

public record CandidateDocumentDownload(Stream Content, string FileName);
