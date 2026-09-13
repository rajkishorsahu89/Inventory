using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class UpdateMyCandidateProfileCommandHandler : IRequestHandler<UpdateMyCandidateProfileCommand>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly ICurrentCandidateContext _currentCandidate;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMyCandidateProfileCommandHandler(ICandidateRepository candidateRepository, ICurrentCandidateContext currentCandidate, IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _currentCandidate = currentCandidate;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateMyCandidateProfileCommand request, CancellationToken cancellationToken)
    {
        var candidate = await _candidateRepository.GetById(_currentCandidate.CandidateId, cancellationToken)
            ?? throw new DomainException("Candidate not found.");

        candidate.UpdateProfile(request.FirstName, request.LastName, request.Phone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
