using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public class CreateCandidateCommandHandler : IRequestHandler<CreateCandidateCommand, Guid>
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCandidateCommandHandler(ICandidateRepository candidateRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateCandidateCommand request, CancellationToken cancellationToken)
    {
        if (await _candidateRepository.GetByEmail(request.Email, cancellationToken) is not null)
            throw new DomainException("A candidate with this email already exists.");

        var candidate = Candidate.Create(_tenantContext.TenantId, request.FirstName, request.LastName, request.Email, request.Phone);

        await _candidateRepository.Add(candidate, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return candidate.Id;
    }
}
