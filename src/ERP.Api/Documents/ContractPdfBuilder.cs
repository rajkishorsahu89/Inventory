using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Modules.HR.Application.Employees;
using ERP.Platform.Organisations;
using Microsoft.AspNetCore.Hosting;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class ContractPdfBuilder
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationProfileService _profileService;
    private readonly IOrganisationComplianceService _complianceService;
    private readonly IWebHostEnvironment _env;
    private readonly IEmployeeReadService _employeeRead;

    public ContractPdfBuilder(IContractsService contracts, ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory,
        IOrganisationProfileService profileService,
        IOrganisationComplianceService complianceService,
        IWebHostEnvironment env,
        IEmployeeReadService employeeRead)
    {
        _contracts = contracts;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _profileService = profileService;
        _complianceService = complianceService;
        _env = env;
        _employeeRead = employeeRead;
    }

    private string AttachmentPath(Guid contractId) =>
        Path.Combine(_env.ContentRootPath, "uploads", "contracts", $"{contractId}.pdf");

    public async Task<(byte[] Pdf, string ContractNumber)?> Build(Guid contractId, CancellationToken ct)
    {
        var c = await _contracts.GetById(contractId, ct);
        if (c is null)
            return null;

        // When the user attached their own PDF, serve it as the contract document.
        // If any electronic signature has been recorded, append a system-generated
        // signature certificate page so the signatures are visible in the download.
        if (c.HasCustomPdf)
        {
            var path = AttachmentPath(contractId);
            if (File.Exists(path))
            {
                var uploaded = await File.ReadAllBytesAsync(path, ct);
                bool anySigned = c.SignedAt.HasValue || c.PartySignedAt.HasValue;
                if (!anySigned)
                    return (uploaded, c.ContractNumber);

                // Build the model so the signature page has org info + signature data
                var orgNameForSig = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";
                var profileForSig = await _profileService.Get(_tenantContext.TenantId, ct);
                var complianceForSig = await _complianceService.Get(_tenantContext.TenantId, ct);
                var sigModel = new ContractPdfModel(
                    orgNameForSig, complianceForSig?.RegisteredAddress,
                    profileForSig?.Phone, profileForSig?.Email, complianceForSig?.Pan,
                    c.ContractNumber, c.Title, c.PartyName, c.PartyType, c.ContractType,
                    c.StartDate, c.EndDate, c.Value, c.Status, null, [],
                    c.SignatureType, c.SignatureName, c.SignatureData, c.SignedAt,
                    c.PartySignatureType, c.PartySignatureName, c.PartySignatureData, c.PartySignedAt);
                var sigPage = new ContractSignaturePageDocument(sigModel).GeneratePdf();
                return (PdfMergeHelper.OverlayOnLastPage(uploaded, sigPage), c.ContractNumber);
            }
        }

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";
        var profile = await _profileService.Get(_tenantContext.TenantId, ct);
        var compliance = await _complianceService.Get(_tenantContext.TenantId, ct);

        string? partyEmployeeCode = null;
        string? partyEmail = null;
        if (c.PartyType == "Employee" && c.PartyId.HasValue)
        {
            var emp = await _employeeRead.GetById(c.PartyId.Value, ct);
            partyEmployeeCode = emp?.EmployeeCode;
            partyEmail = emp?.Email;
        }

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
            c.PartySignedAt,
            partyEmployeeCode,
            partyEmail);

        var pdf = new ContractDocument(model).GeneratePdf();
        return (pdf, c.ContractNumber);
    }

    public async Task<(byte[] Pdf, string ContractNumber)?> BuildPublic(string token, CancellationToken ct)
    {
        var pub = await _contracts.GetBySigningToken(token, ct);
        if (pub is null) return null;

        if (pub.HasCustomPdf)
        {
            var path = AttachmentPath(pub.ContractId);
            if (File.Exists(path))
            {
                var uploaded = await File.ReadAllBytesAsync(path, ct);
                bool pubAnySigned = pub.OrgSignedAt.HasValue;
                if (!pubAnySigned)
                    return (uploaded, pub.ContractNumber);

                var pubSigModel = new ContractPdfModel(
                    pub.OrgName ?? "Organisation", null, null, null, null,
                    pub.ContractNumber, pub.Title, pub.PartyName, pub.PartyType, pub.ContractType,
                    pub.StartDate, pub.EndDate, pub.Value, pub.Status, null, [],
                    pub.OrgSignatureType, pub.OrgSignatureName, pub.OrgSignatureData, pub.OrgSignedAt,
                    null, null, null, null);
                var pubSigPage = new ContractSignaturePageDocument(pubSigModel).GeneratePdf();
                return (PdfMergeHelper.OverlayOnLastPage(uploaded, pubSigPage), pub.ContractNumber);
            }
        }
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
