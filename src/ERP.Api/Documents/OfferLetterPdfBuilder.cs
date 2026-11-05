using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Application.Recruitment.Offers;
using ERP.Platform.Organisations;
using MediatR;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

// Same shape as PayslipPdfBuilder: composes an OfferDto (HR module) with a
// JobApplicationDto (candidate name/email, posting title — also HR module) and
// the org name (Platform), which is exactly the cross-module orchestration that
// belongs at the API layer, not inside any one module.
public class OfferLetterPdfBuilder
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public OfferLetterPdfBuilder(IMediator mediator, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<byte[]?> Build(Guid jobApplicationId, CancellationToken cancellationToken)
    {
        var offer = await _mediator.Send(new GetOfferForApplicationQuery(jobApplicationId), cancellationToken);
        if (offer is null)
            return null;

        var application = await _mediator.Send(new GetJobApplicationQuery(jobApplicationId), cancellationToken);
        if (application is null)
            return null;

        var organisationName = await _organisationDirectory.GetName(_tenantContext.TenantId, cancellationToken) ?? "Your organisation";

        var model = new OfferLetterPdfModel(
            organisationName,
            application.CandidateName,
            application.CandidateEmail,
            application.JobPostingTitle,
            offer.OfferedCtc,
            offer.ProposedStartDate,
            offer.Notes,
            offer.Status,
            offer.ExtendedAt,
            offer.BasicMonthly,
            offer.HraMonthly,
            offer.SpecialAllowanceMonthly,
            offer.LtaMonthly,
            offer.MobileMonthly,
            offer.PetrolMonthly,
            offer.DriverMonthly,
            offer.ProfessionalImprovementMonthly,
            offer.InternetMonthly);

        return new OfferLetterDocument(model).GeneratePdf();
    }
}
