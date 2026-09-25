using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class CreateJobApplicationCommandHandler : IRequestHandler<CreateJobApplicationCommand, Guid>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateJobApplicationCommandHandler(
        IJobApplicationRepository applicationRepository,
        IJobPostingRepository jobPostingRepository,
        ICandidateRepository candidateRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _jobPostingRepository = jobPostingRepository;
        _candidateRepository = candidateRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateJobApplicationCommand request, CancellationToken cancellationToken)
    {
        var jobPosting = await _jobPostingRepository.GetById(request.JobPostingId, cancellationToken)
            ?? throw new DomainException("Job posting not found.");
        // Same rule the public careers apply endpoint already enforces — a closed
        // posting shouldn't grow its pipeline through either door.
        if (jobPosting.Status != JobPostingStatus.Open)
            throw new DomainException("This job posting is closed and can no longer accept applications.");
        if (await _candidateRepository.GetById(request.CandidateId, cancellationToken) is null)
            throw new DomainException("Candidate not found.");
        if (await _applicationRepository.ExistsForCandidateAndPosting(request.CandidateId, request.JobPostingId, cancellationToken))
            throw new DomainException("This candidate is already in the pipeline for this job posting.");

        var source = request.Source is null ? ApplicationSource.Other : Enum.Parse<ApplicationSource>(request.Source);
        var application = JobApplication.Create(_tenantContext.TenantId, request.JobPostingId, request.CandidateId, source, request.SourceDetail);

        await _applicationRepository.Add(application, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return application.Id;
    }
}
