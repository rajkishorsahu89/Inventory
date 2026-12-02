using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Platform.Email;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class ScheduleInterviewCommandHandler : IRequestHandler<ScheduleInterviewCommand, Guid>
{
    private readonly IInterviewRepository _interviewRepository;
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;

    public ScheduleInterviewCommandHandler(
        IInterviewRepository interviewRepository,
        IJobApplicationRepository applicationRepository,
        IEmployeeRepository employeeRepository,
        ICandidateRepository candidateRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates)
    {
        _interviewRepository = interviewRepository;
        _applicationRepository = applicationRepository;
        _employeeRepository = employeeRepository;
        _candidateRepository = candidateRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
    }

    public async Task<Guid> Handle(ScheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.JobApplicationId, cancellationToken)
            ?? throw new DomainException("Application not found.");
        if (await _employeeRepository.GetById(request.InterviewerEmployeeId, cancellationToken) is null)
            throw new DomainException("Interviewer not found.");

        var interview = Interview.Schedule(
            _tenantContext.TenantId, request.JobApplicationId, request.InterviewerEmployeeId, request.ScheduledAt, request.RoundLabel, request.Notes);

        await _interviewRepository.Add(interview, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _ = Task.Run(() => NotifyCandidate(application.CandidateId, request, cancellationToken), CancellationToken.None);

        return interview.Id;
    }

    private async Task NotifyCandidate(Guid candidateId, ScheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var candidate = await _candidateRepository.GetById(candidateId, cancellationToken);
            if (candidate is null) return;

            var roundLabel = request.RoundLabel ?? "Interview";
            var scheduledAt = request.ScheduledAt.ToString("d MMM yyyy, h:mm tt");

            var (subject, body) = await _emailTemplates.Render(
                _tenantContext.TenantId,
                EmailTemplateCatalog.CandidateInterviewScheduled,
                new Dictionary<string, string>
                {
                    ["FirstName"]  = candidate.FirstName,
                    ["RoundLabel"] = roundLabel,
                    ["ScheduledAt"] = scheduledAt,
                },
                cancellationToken);

            await _emailSender.SendAsync(candidate.Email, subject, body, cancellationToken,
                context: EmailTemplateCatalog.CandidateInterviewScheduled);
        }
        catch
        {
            // best-effort: never fail the interview scheduling for a notification error
        }
    }
}
