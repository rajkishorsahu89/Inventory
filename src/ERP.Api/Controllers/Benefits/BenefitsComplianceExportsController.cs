using ERP.Api.ComplianceExports;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Benefits;

// Indian statutory compliance exports owned by Benefits — PF ECR and the ESI
// Return. Structurally correct, not EPFO/ESIC-portal validated — see each
// builder's own doc comment. Generate-on-demand-and-stream, same as Form16/24Q:
// nothing is persisted.
[ApiController]
[Route("api/benefits/compliance-exports")]
[Authorize]
[RequireModule("BENEFITS")]
public class BenefitsComplianceExportsController : ControllerBase
{
    private readonly PfEcrFileBuilder _pfEcrFileBuilder;
    private readonly EsiReturnFileBuilder _esiReturnFileBuilder;

    public BenefitsComplianceExportsController(PfEcrFileBuilder pfEcrFileBuilder, EsiReturnFileBuilder esiReturnFileBuilder)
    {
        _pfEcrFileBuilder = pfEcrFileBuilder;
        _esiReturnFileBuilder = esiReturnFileBuilder;
    }

    [HttpGet("pf-ecr/month/{month:int}/year/{year:int}")]
    [RequirePermission("PfEcr.Export")]
    public async Task<IActionResult> GetPfEcr(int month, int year, CancellationToken cancellationToken)
    {
        var file = await _pfEcrFileBuilder.Build(month, year, cancellationToken);
        return file is null
            ? NotFound()
            : File(file, "text/plain", $"PF-ECR-{year}-{month:D2}.txt");
    }

    [HttpGet("esi-return/fy/{financialYearStartYear:int}/half/{half:int}")]
    [RequirePermission("EsiReturn.Export")]
    public async Task<IActionResult> GetEsiReturn(int financialYearStartYear, int half, CancellationToken cancellationToken)
    {
        var file = await _esiReturnFileBuilder.Build(financialYearStartYear, half, cancellationToken);
        return file is null
            ? NotFound()
            : File(file, "text/plain", $"ESI-Return-H{half}-{financialYearStartYear}.txt");
    }
}
