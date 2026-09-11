using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record CandidateResumeDownload(Stream Content, string FileName);

public record DownloadCandidateResumeQuery(Guid CandidateId) : IRequest<CandidateResumeDownload?>;
