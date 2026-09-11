using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class UpdateJobPostingCommandHandler : IRequestHandler<UpdateJobPostingCommand>
{
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateJobPostingCommandHandler(
        IJobPostingRepository jobPostingRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IUnitOfWork unitOfWork)
    {
        _jobPostingRepository = jobPostingRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateJobPostingCommand request, CancellationToken cancellationToken)
    {
        var jobPosting = await _jobPostingRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Job posting not found.");

        if (request.DepartmentId is not null && await _departmentRepository.GetById(request.DepartmentId.Value, cancellationToken) is null)
            throw new DomainException("Department not found.");

        if (request.DesignationId is not null && await _designationRepository.GetById(request.DesignationId.Value, cancellationToken) is null)
            throw new DomainException("Designation not found.");

        var employmentType = Enum.Parse<EmploymentType>(request.EmploymentType, ignoreCase: true);
        jobPosting.Update(request.Title, request.DepartmentId, request.DesignationId, request.Description, employmentType, request.PositionsCount);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
