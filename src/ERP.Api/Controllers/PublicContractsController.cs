using ERP.Api.Documents;
using ERP.Modules.Contracts.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/public/contracts")]
[AllowAnonymous]
public class PublicContractsController : ControllerBase
{
    private readonly IContractsService _contracts;
    private readonly ContractPdfBuilder _pdfBuilder;

    public PublicContractsController(IContractsService contracts, ContractPdfBuilder pdfBuilder)
    {
        _contracts = contracts;
        _pdfBuilder = pdfBuilder;
    }

    [HttpGet("sign/{token}")]
    public async Task<IActionResult> Get(string token, CancellationToken ct)
    {
        var pub = await _contracts.GetBySigningToken(token, ct);
        return pub is null ? NotFound() : Ok(pub);
    }

    [HttpPost("sign/{token}")]
    public async Task<IActionResult> Sign(string token, [FromBody] SignContractRequest request, CancellationToken ct)
    {
        var ok = await _contracts.SignByToken(token, request, ct);
        if (!ok) return BadRequest(new { error = "Invalid, expired, or already-used signing link." });
        return NoContent();
    }

    [HttpGet("sign/{token}/pdf")]
    public async Task<IActionResult> GetPdf(string token, CancellationToken ct)
    {
        var result = await _pdfBuilder.BuildPublic(token, ct);
        if (result is null) return NotFound();
        var (pdf, contractNumber) = result.Value;
        return File(pdf, "application/pdf", $"{contractNumber}.pdf");
    }
}
