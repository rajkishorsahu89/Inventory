using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Platform.Email;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class AdvanceApplicationStageCommandHandler : IRequestHandler<AdvanceApplicationStageCommand>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;

    public AdvanceApplicationStageCommandHandler(
        IJobApplicationRepository applicationRepository,
        ICandidateRepository candidateRepository,
        IJobPostingRepository jobPostingRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates)
    {
        _applicationRepository = applicationRepository;
        _candidateRepository = candidateRepository;
        _jobPostingRepository = jobPostingRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
    }

    public async Task Handle(AdvanceApplicationStageCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Application not found.");

        var stage = Enum.Parse<JobApplicationStage>(request.Stage, ignoreCase: true);
        application.AdvanceStage(stage, request.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _ = Task.Run(() => NotifyCandidate(application, stage, cancellationToken), CancellationToken.None);
    }

    private async Task NotifyCandidate(JobApplication application, JobApplicationStage stage, CancellationToken cancellationToken)
    {
        try
        {
            var candidate = await _candidateRepository.GetById(application.CandidateId, cancellationToken);
            if (candidate is null) return;

            var posting = await _jobPostingRepository.GetById(application.JobPostingId, cancellationToken);
            var jobTitle = posting?.Title ?? "your applied role";

            var (subject, body) = await _emailTemplates.Render(
                _tenantContext.TenantId,
                EmailTemplateCatalog.CandidateStageAdvanced,
                new Dictionary<string, string>
                {
                    ["FirstName"] = candidate.FirstName,
                    ["JobTitle"]  = jobTitle,
                    ["NewStage"]  = stage.ToString(),
                },
                cancellationToken);

            await _emailSender.SendAsync(candidate.Email, subject, body, cancellationToken,
                context: EmailTemplateCatalog.CandidateStageAdvanced);
        }
        catch
        {
            // best-effort: never fail the stage advance for a notification error
        }
    }
}
