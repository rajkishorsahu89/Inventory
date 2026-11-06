using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.JobHistory;
using ERP.Modules.HR.Domain.Onboarding;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class HireApplicationCommandHandler : IRequestHandler<HireApplicationCommand, HireApplicationResult>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IOfferRepository _offerRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeJobHistoryRepository _jobHistoryRepository;
    private readonly IOnboardingTaskRepository _onboardingTaskRepository;
    private readonly INotificationBroadcaster _broadcaster;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public HireApplicationCommandHandler(
        IJobApplicationRepository applicationRepository,
        IJobPostingRepository jobPostingRepository,
        ICandidateRepository candidateRepository,
        IOfferRepository offerRepository,
        IEmployeeRepository employeeRepository,
        IEmployeeJobHistoryRepository jobHistoryRepository,
        IOnboardingTaskRepository onboardingTaskRepository,
        INotificationBroadcaster broadcaster,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _jobPostingRepository = jobPostingRepository;
        _candidateRepository = candidateRepository;
        _offerRepository = offerRepository;
        _employeeRepository = employeeRepository;
        _jobHistoryRepository = jobHistoryRepository;
        _onboardingTaskRepository = onboardingTaskRepository;
        _broadcaster = broadcaster;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<HireApplicationResult> Handle(HireApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Application not found.");

        // JobApplication.Hire() will also reject a non-Offer-stage application, but
        // that alone can't tell whether the offer was actually accepted (Offer is a
        // separate aggregate) — checked here, before any Employee/onboarding rows
        // are created, so a pending or declined offer fails fast with no side effects.
        var offer = await _offerRepository.GetByJobApplicationId(application.Id, cancellationToken);
        if (offer is null || offer.Status != OfferStatus.Accepted)
            throw new DomainException("This candidate's offer must be accepted before they can be hired.");

        var jobPosting = await _jobPostingRepository.GetById(application.JobPostingId, cancellationToken)
            ?? throw new DomainException("Job posting not found.");
        var candidate = await _candidateRepository.GetById(application.CandidateId, cancellationToken)
            ?? throw new DomainException("Candidate not found.");

        var employeeCode = $"EMP-{await _employeeRepository.Count(cancellationToken) + 1:D4}";

        var employee = Employee.Create(
            _tenantContext.TenantId, employeeCode, candidate.FirstName, candidate.LastName, candidate.Email,
            request.DateOfJoining, jobPosting.DepartmentId, jobPosting.DesignationId, request.BranchId, request.ManagerId);
        await _employeeRepository.Add(employee, cancellationToken);

        var jobHistoryEntry = EmployeeJobHistory.Record(
            _tenantContext.TenantId, employee.Id, request.DateOfJoining,
            jobPosting.DepartmentId, jobPosting.DesignationId, request.BranchId, request.ManagerId, "Hired");
        await _jobHistoryRepository.Add(jobHistoryEntry, cancellationToken);

        foreach (var (title, category) in DefaultOnboardingTasks.Items)
        {
            var task = OnboardingTask.Create(_tenantContext.TenantId, employee.Id, title, category, dueDate: null);
            await _onboardingTaskRepository.Add(task, cancellationToken);
        }

        application.Hire(employee.Id);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            var candidateName = $"{candidate.FirstName} {candidate.LastName}";
            await _broadcaster.BroadcastToTenant(
                _tenantContext.TenantId,
                $"New hire — {candidateName}",
                $"{candidateName} has been hired as {jobPosting.Title}. Onboarding tasks have been created automatically.",
                "/hr/onboarding",
                NotificationCategory.Recruitment,
                cancellationToken);
        }
        catch { /* notification failure must not fail the hire transaction */ }

        return new HireApplicationResult(employee.Id, offer.OfferedCtc);
    }
}
