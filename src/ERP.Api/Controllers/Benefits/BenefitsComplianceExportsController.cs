using ERP.Api.ComplianceExports;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Benefits;

// Indian statutory compliance exports owned by Benefits — PF ECR (ESI Return joins
// this controller in a later phase). Structurally correct, not EPFO-portal
// validated — see PfEcrFileBuilder's own doc comment. Generate-on-demand-and-
// stream, same as Form16/24Q: nothing is persisted.
[ApiController]
[Route("api/benefits/compliance-exports")]
[Authorize]
[RequireModule("BENEFITS")]
public class BenefitsComplianceExportsController : ControllerBase
{
    private readonly PfEcrFileBuilder _pfEcrFileBuilder;

    public BenefitsComplianceExportsController(PfEcrFileBuilder pfEcrFileBuilder)
    {
        _pfEcrFileBuilder = pfEcrFileBuilder;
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
}
