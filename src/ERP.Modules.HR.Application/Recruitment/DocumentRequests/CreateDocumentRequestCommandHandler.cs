using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public class CreateDocumentRequestCommandHandler : IRequestHandler<CreateDocumentRequestCommand, Guid>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly ICandidateDocumentRequestRepository _requestRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDocumentRequestCommandHandler(
        ICandidateRepository candidateRepository,
        ICandidateDocumentRequestRepository requestRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _requestRepository = requestRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateDocumentRequestCommand request, CancellationToken cancellationToken)
    {
        if (await _candidateRepository.GetById(request.CandidateId, cancellationToken) is null)
            throw new DomainException("Candidate not found.");

        var docRequest = CandidateDocumentRequest.Create(_tenantContext.TenantId, request.CandidateId, request.Title, request.Description);
        await _requestRepository.Add(docRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return docRequest.Id;
    }
}
