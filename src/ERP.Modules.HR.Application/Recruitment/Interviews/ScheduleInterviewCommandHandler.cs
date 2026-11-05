using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class ScheduleInterviewCommandHandler : IRequestHandler<ScheduleInterviewCommand, Guid>
{
    private readonly IInterviewRepository _interviewRepository;
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleInterviewCommandHandler(
        IInterviewRepository interviewRepository,
        IJobApplicationRepository applicationRepository,
        IEmployeeRepository employeeRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _interviewRepository = interviewRepository;
        _applicationRepository = applicationRepository;
        _employeeRepository = employeeRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(ScheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        if (await _applicationRepository.GetById(request.JobApplicationId, cancellationToken) is null)
            throw new DomainException("Application not found.");
        if (await _employeeRepository.GetById(request.InterviewerEmployeeId, cancellationToken) is null)
            throw new DomainException("Interviewer not found.");

        var interview = Interview.Schedule(
            _tenantContext.TenantId, request.JobApplicationId, request.InterviewerEmployeeId, request.ScheduledAt, request.RoundLabel, request.Notes);

        await _interviewRepository.Add(interview, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return interview.Id;
    }
}
