using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForFinancialYear;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetAllDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetPendingDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.RejectDeclaration;
using ERP.Modules.Tax.Application.TaxDeclarations.VerifyDeclaration;
using ERP.Modules.Tax.Application.TaxProofDocuments;
using ERP.Modules.Tax.Application.TaxProofDocuments.ApproveProofSubmission;
using ERP.Modules.Tax.Application.TaxProofDocuments.RequestProofResubmission;
using ERP.Modules.Tax.Application.TaxProofDocuments.ReviewProofDocument;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/declarations")]
[Authorize]
[RequireModule("TAX")]
public class TaxDeclarationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IEmployeeTaxDeclarationReadService _declarationReadService;
    private readonly ITaxProofDocumentReadService _proofDocReadService;
    private readonly IEmployeeProofSubmissionReadService _proofSubmissionReadService;
    private readonly ITaxCalculationService _taxCalculationService;

    public TaxDeclarationsController(
        IMediator mediator,
        IEmployeeTaxDeclarationReadService declarationReadService,
        ITaxProofDocumentReadService proofDocReadService,
        IEmployeeProofSubmissionReadService proofSubmissionReadService,
        ITaxCalculationService taxCalculationService)
    {
        _mediator = mediator;
        _declarationReadService = declarationReadService;
        _proofDocReadService = proofDocReadService;
        _proofSubmissionReadService = proofSubmissionReadService;
        _taxCalculationService = taxCalculationService;
    }

    [HttpGet]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeTaxDeclarationDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllDeclarationsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<EmployeeTaxDeclarationDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken);
        return declaration is null ? NotFound() : Ok(declaration);
    }

    [HttpGet("pending")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeTaxDeclarationDto>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingDeclarationsQuery(), cancellationToken));

    [HttpGet("{id:guid}/proof-documents")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<IReadOnlyList<TaxProofDocumentDto>>> GetProofDocuments(Guid id, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken)
            ?? throw new DomainException("Declaration not found.");
        var docs = await _proofDocReadService.GetForEmployee(declaration.EmployeeId, declaration.FinancialYearStartYear, cancellationToken);
        return Ok(docs);
    }

    [HttpGet("{id:guid}/proof-documents/{docId:guid}/download")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<IActionResult> DownloadProofDocument(Guid id, Guid docId, CancellationToken cancellationToken)
    {
        var result = await _proofDocReadService.Download(docId, cancellationToken);
        if (result is null) return NotFound();
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    [HttpPost("{id:guid}/proof-documents/{docId:guid}/review")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> ReviewProofDocument(Guid id, Guid docId, ReviewProofDocumentRequest body, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<ProofDocumentReviewAction>(body.Action, ignoreCase: true, out var action))
            return BadRequest("Action must be 'Accept', 'Reject', or 'RequestResubmit'.");
        await _mediator.Send(new ReviewProofDocumentCommand(docId, action, body.Note), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/proof-submission")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<EmployeeProofSubmissionDto>> GetProofSubmission(Guid id, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken)
            ?? throw new DomainException("Declaration not found.");
        var submission = await _proofSubmissionReadService.GetByEmployeeAndYear(declaration.EmployeeId, declaration.FinancialYearStartYear, cancellationToken);
        if (submission is null) return NotFound();
        return Ok(submission);
    }

    [HttpPost("{id:guid}/proof-submission/approve")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> ApproveProofSubmission(Guid id, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken)
            ?? throw new DomainException("Declaration not found.");
        await _mediator.Send(new ApproveProofSubmissionCommand(declaration.EmployeeId, declaration.FinancialYearStartYear), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/proof-submission/request-resubmission")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> RequestProofResubmission(Guid id, RequestResubmissionBody body, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken)
            ?? throw new DomainException("Declaration not found.");
        await _mediator.Send(new RequestProofResubmissionCommand(declaration.EmployeeId, declaration.FinancialYearStartYear, body.Notes), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/tax-computation")]
    [RequirePermission("TaxDeclaration.View")]
    public async Task<ActionResult<DeclarationTaxComputationResponse?>> GetTaxComputation(Guid id, CancellationToken cancellationToken)
    {
        var declaration = await _declarationReadService.GetById(id, cancellationToken)
            ?? throw new DomainException("Declaration not found.");
        var fy = declaration.FinancialYearStartYear;
        var employeeId = declaration.EmployeeId;

        var items = await _mediator.Send(new GetPayrollItemsForFinancialYearQuery(employeeId, fy), cancellationToken);

        decimal annualBasic, annualHra, annualGross, annualCtc, annualEmployeePf, annualNpsEmployer;
        bool isProjected;

        if (items.Count > 0)
        {
            var ytdHra = items.Sum(i => i.Hra);
            var ytdGross = items.Sum(i => i.GrossPay);
            var last = items.OrderByDescending(i => i.PayPeriodYear).ThenByDescending(i => i.PayPeriodMonth).First();
            var monthsRemaining = Math.Max(0, FinancialYear.MonthsRemainingInFinancialYear(last.PayPeriodMonth, last.PayPeriodYear) - 1);
            var recurringGross = last.GrossPay - last.BonusAmount;
            annualBasic = last.Basic * 12;
            annualHra = ytdHra + (last.Hra * monthsRemaining);
            annualGross = ytdGross + (recurringGross * monthsRemaining);
            annualCtc = recurringGross * 12;
            annualEmployeePf = items.Sum(i => i.PfEmployeeContribution) + (last.PfEmployeeContribution * monthsRemaining);
            var structure = await _mediator.Send(new GetSalaryStructureQuery(employeeId), cancellationToken);
            annualNpsEmployer = structure is not null ? structure.NpsEmployerContribution * 12 : 0;
            isProjected = false;
        }
        else
        {
            return Ok(null);
        }
        var breakup = await _taxCalculationService.GetAnnualBreakup(employeeId, fy, annualGross, annualBasic, annualHra, cancellationToken, annualEmployeePf, annualNpsEmployer);
        return Ok(new DeclarationTaxComputationResponse(breakup, isProjected, annualCtc));
    }

    [HttpPost("{id:guid}/verify")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Verify(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new VerifyDeclarationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Reject(Guid id, RejectDeclarationRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectDeclarationCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }
}

public record RejectDeclarationRequest(string? Reason);
public record RequestResubmissionBody(string? Notes);
public record ReviewProofDocumentRequest(string Action, string? Note);
public record DeclarationTaxComputationResponse(TaxAnnualBreakupResult Breakup, bool IsProjected, decimal AnnualCtc);
