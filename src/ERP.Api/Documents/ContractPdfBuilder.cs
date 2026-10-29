using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class ContractPdfBuilder
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationProfileService _profileService;
    private readonly IOrganisationComplianceService _complianceService;

    public ContractPdfBuilder(IContractsService contracts, ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory,
        IOrganisationProfileService profileService,
        IOrganisationComplianceService complianceService)
    {
        _contracts = contracts;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _profileService = profileService;
        _complianceService = complianceService;
    }

    public async Task<(byte[] Pdf, string ContractNumber)?> Build(Guid contractId, CancellationToken ct)
    {
        var c = await _contracts.GetById(contractId, ct);
        if (c is null)
            return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";
        var profile = await _profileService.Get(_tenantContext.TenantId, ct);
        var compliance = await _complianceService.Get(_tenantContext.TenantId, ct);

        var lines = c.Lines.Select(l => new ContractLineModel(l.Description, l.Qty, l.UnitPrice, l.Amount)).ToList();

        var model = new ContractPdfModel(
            orgName,
            compliance?.RegisteredAddress,
            profile?.Phone,
            profile?.Email,
            compliance?.Pan,
            c.ContractNumber,
            c.Title,
            c.PartyName,
            c.PartyType,
            c.ContractType,
            c.StartDate,
            c.EndDate,
            c.Value,
            c.Status,
            c.Notes,
            lines,
            c.SignatureType,
            c.SignatureName,
            c.SignatureData,
            c.SignedAt,
            c.PartySignatureType,
            c.PartySignatureName,
            c.PartySignatureData,
            c.PartySignedAt);

        var pdf = new ContractDocument(model).GeneratePdf();
        return (pdf, c.ContractNumber);
    }

    public async Task<(byte[] Pdf, string ContractNumber)?> BuildPublic(string token, CancellationToken ct)
    {
        var pub = await _contracts.GetBySigningToken(token, ct);
        if (pub is null) return null;
        var lines = pub.Lines.Select(l => new ContractLineModel(l.Description, l.Qty, l.UnitPrice, l.Amount)).ToList();
        var orgName = string.IsNullOrWhiteSpace(pub.OrgName) ? "Organisation" : pub.OrgName;
        var model = new ContractPdfModel(
            orgName, null, null, null, null,
            pub.ContractNumber, pub.Title, pub.PartyName, pub.PartyType,
            pub.ContractType, pub.StartDate, pub.EndDate, pub.Value,
            pub.Status, pub.Notes, lines,
            pub.OrgSignatureType, pub.OrgSignatureName, pub.OrgSignatureData, pub.OrgSignedAt,
            null, null, null, null);
        var pdf = new ContractDocument(model).GeneratePdf();
        return (pdf, pub.ContractNumber);
    }
}
