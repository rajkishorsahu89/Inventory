using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Recruitment;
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
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public ExtendOfferCommandHandler(
        IJobApplicationRepository applicationRepository,
        IOfferRepository offerRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _offerRepository = offerRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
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

        return offer.Id;
    }
}
