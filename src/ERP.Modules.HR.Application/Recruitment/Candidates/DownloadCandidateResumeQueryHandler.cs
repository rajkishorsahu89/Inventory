using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public class DownloadCandidateResumeQueryHandler : IRequestHandler<DownloadCandidateResumeQuery, CandidateResumeDownload?>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IResumeStorage _storage;

    public DownloadCandidateResumeQueryHandler(ICandidateRepository candidateRepository, IResumeStorage storage)
    {
        _candidateRepository = candidateRepository;
        _storage = storage;
    }

    public async Task<CandidateResumeDownload?> Handle(DownloadCandidateResumeQuery request, CancellationToken cancellationToken)
    {
        var candidate = await _candidateRepository.GetById(request.CandidateId, cancellationToken);
        if (candidate?.ResumeStorageKey is null)
            return null;

        var stream = await _storage.Open(candidate.ResumeStorageKey, cancellationToken);
        return new CandidateResumeDownload(stream, candidate.ResumeFileName ?? "resume");
    }
}
