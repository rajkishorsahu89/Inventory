using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Platform.Email;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

// Advancing to the Offer stage and creating the Offer record happen together,
// same shape as HireApplicationCommandHandler advancing to Hired while creating
// the Employee — one action from the caller's point of view, two related writes.
// AdvanceStage's forward-only rule means this can only run once per application
// in this version: there's no "revise the offer" path yet, only extend once.
public class ExtendOfferCommandHandler : IRequestHandler<ExtendOfferCommand, Guid>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IOfferRepository _offerRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;

    public ExtendOfferCommandHandler(
        IJobApplicationRepository applicationRepository,
        IOfferRepository offerRepository,
        ICandidateRepository candidateRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates)
    {
        _applicationRepository = applicationRepository;
        _offerRepository = offerRepository;
        _candidateRepository = candidateRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
    }

    public async Task<Guid> Handle(ExtendOfferCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.JobApplicationId, cancellationToken)
            ?? throw new DomainException("Application not found.");

        if (application.Stage != JobApplicationStage.Offer)
            application.AdvanceStage(JobApplicationStage.Offer, request.Notes);

        var offer = Offer.Extend(
            _tenantContext.TenantId,
            application.Id,
            request.OfferedCtc,
            request.ProposedStartDate,
            request.Notes,
            request.BasicMonthly,
            request.HraMonthly,
            request.SpecialAllowanceMonthly,
            request.LtaMonthly,
            request.MobileMonthly,
            request.PetrolMonthly,
            request.DriverMonthly,
            request.ProfessionalImprovementMonthly,
            request.InternetMonthly);
        await _offerRepository.Add(offer, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _ = Task.Run(() => NotifyCandidate(application.CandidateId, request, cancellationToken), CancellationToken.None);

        return offer.Id;
    }

    private async Task NotifyCandidate(Guid candidateId, ExtendOfferCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var candidate = await _candidateRepository.GetById(candidateId, cancellationToken);
            if (candidate is null) return;

            var ctcFormatted = request.OfferedCtc.ToString("N0");
            var startDate = request.ProposedStartDate?.ToString("d MMM yyyy") ?? "";

            var (subject, body) = await _emailTemplates.Render(
                _tenantContext.TenantId,
                EmailTemplateCatalog.CandidateOfferExtended,
                new Dictionary<string, string>
                {
                    ["FirstName"]        = candidate.FirstName,
                    ["OfferedCtc"]       = ctcFormatted,
                    ["ProposedStartDate"] = startDate,
                },
                cancellationToken);

            await _emailSender.SendAsync(candidate.Email, subject, body, cancellationToken,
                context: EmailTemplateCatalog.CandidateOfferExtended);
        }
        catch
        {
            // best-effort: never fail the offer extension for a notification error
        }
    }
}
