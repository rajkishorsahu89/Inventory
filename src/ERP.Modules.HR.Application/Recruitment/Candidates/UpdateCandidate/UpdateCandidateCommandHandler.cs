using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates.UpdateCandidate;

public class UpdateCandidateCommandHandler : IRequestHandler<UpdateCandidateCommand>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCandidateCommandHandler(ICandidateRepository candidateRepository, IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateCandidateCommand request, CancellationToken cancellationToken)
    {
        var candidate = await _candidateRepository.GetById(request.CandidateId, cancellationToken)
            ?? throw new DomainException("Candidate not found.");

        candidate.UpdateProfile(request.FirstName, request.LastName, request.Phone);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
