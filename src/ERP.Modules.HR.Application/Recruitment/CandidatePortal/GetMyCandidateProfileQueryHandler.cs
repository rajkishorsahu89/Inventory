using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class GetMyCandidateProfileQueryHandler : IRequestHandler<GetMyCandidateProfileQuery, CandidateProfileDto?>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly ICurrentCandidateContext _currentCandidate;

    public GetMyCandidateProfileQueryHandler(ICandidateRepository candidateRepository, ICurrentCandidateContext currentCandidate)
    {
        _candidateRepository = candidateRepository;
        _currentCandidate = currentCandidate;
    }

    public async Task<CandidateProfileDto?> Handle(GetMyCandidateProfileQuery request, CancellationToken cancellationToken)
    {
        var candidate = await _candidateRepository.GetById(_currentCandidate.CandidateId, cancellationToken);
        return candidate is null
            ? null
            : new CandidateProfileDto(candidate.Id, candidate.FirstName, candidate.LastName, candidate.Email, candidate.Phone, candidate.ResumeFileName, candidate.CreatedAt);
    }
}
