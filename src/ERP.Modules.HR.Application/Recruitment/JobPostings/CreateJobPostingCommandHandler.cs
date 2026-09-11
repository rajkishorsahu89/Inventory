using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class CreateJobPostingCommandHandler : IRequestHandler<CreateJobPostingCommand, Guid>
{
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateJobPostingCommandHandler(
        IJobPostingRepository jobPostingRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _jobPostingRepository = jobPostingRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateJobPostingCommand request, CancellationToken cancellationToken)
    {
        if (request.DepartmentId is not null && await _departmentRepository.GetById(request.DepartmentId.Value, cancellationToken) is null)
            throw new DomainException("Department not found.");

        if (request.DesignationId is not null && await _designationRepository.GetById(request.DesignationId.Value, cancellationToken) is null)
            throw new DomainException("Designation not found.");

        var employmentType = Enum.Parse<EmploymentType>(request.EmploymentType, ignoreCase: true);
        var jobPosting = JobPosting.Create(
            _tenantContext.TenantId, request.Title, request.DepartmentId, request.DesignationId,
            request.Description, employmentType, request.PositionsCount);

        await _jobPostingRepository.Add(jobPosting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return jobPosting.Id;
    }
}
