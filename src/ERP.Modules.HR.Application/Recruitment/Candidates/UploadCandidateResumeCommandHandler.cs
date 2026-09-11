using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public class UploadCandidateResumeCommandHandler : IRequestHandler<UploadCandidateResumeCommand>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IResumeStorage _storage;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UploadCandidateResumeCommandHandler(
        ICandidateRepository candidateRepository, IResumeStorage storage, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _storage = storage;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UploadCandidateResumeCommand request, CancellationToken cancellationToken)
    {
        var candidate = await _candidateRepository.GetById(request.CandidateId, cancellationToken)
            ?? throw new DomainException("Candidate not found.");

        var extension = Path.GetExtension(request.FileName);
        var storageKey = await _storage.Save(_tenantContext.TenantId, request.CandidateId, extension, request.Content, cancellationToken);

        candidate.AttachResume(storageKey, request.FileName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
