using ERP.Api.Documents;
using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Application;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Sales.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Organisations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ERP.Api.Controllers;

public record ContractEmailRequest(string RecipientEmail);
public record SendForSignatureRequest(string RecipientEmail);

[ApiController]
[Route("api/contracts")]
[Authorize]
[RequireModule("CONTRACTS")]
[RequirePermission("Contract.View")]
public class ContractsController : ControllerBase
{
    private readonly IContractsService _contracts;
    private readonly ITenantContext _tenant;
    private readonly ContractPdfBuilder _pdfBuilder;
    private readonly ContractEmailSender _emailSender;
    private readonly IOrganisationDirectory _orgDir;
    private readonly ISalesService _sales;
    private readonly IEmployeeReadService _employees;
    private readonly string _frontendBase;
    private readonly string _uploadsDir;

    public ContractsController(IContractsService contracts, ITenantContext tenant, ContractPdfBuilder pdfBuilder, ContractEmailSender emailSender, IOrganisationDirectory orgDir, ISalesService sales, IEmployeeReadService employees, IConfiguration config, IWebHostEnvironment env)
    {
        _contracts = contracts;
        _tenant = tenant;
        _pdfBuilder = pdfBuilder;
        _emailSender = emailSender;
        _orgDir = orgDir;
        _sales = sales;
        _employees = employees;
        _frontendBase = config["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
        _uploadsDir = Path.Combine(env.ContentRootPath, "uploads", "contracts");
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _contracts.GetAll(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var c = await _contracts.GetById(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContractRequest request, CancellationToken ct)
        => Ok(new { id = await _contracts.Create(_tenant.TenantId, request, ct) });

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateContractRequest request, CancellationToken ct)
    {
        await _contracts.Update(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/sign")]
    public async Task<IActionResult> Sign(Guid id, [FromBody] SignContractRequest request, CancellationToken ct)
    {
        await _contracts.Sign(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/terminate")]
    public async Task<IActionResult> Terminate(Guid id, CancellationToken ct)
    {
        await _contracts.Terminate(id, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _contracts.Delete(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/renew")]
    public async Task<IActionResult> Renew(Guid id, CancellationToken ct)
    {
        var newId = await _contracts.Renew(id, ct);
        return Ok(new { id = newId });
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken ct)
        => Ok(await _contracts.GetHistory(id, ct));

    [HttpGet("renewal-due")]
    public async Task<IActionResult> GetRenewalDue([FromQuery] int withinDays = 30, CancellationToken ct = default)
        => Ok(await _contracts.GetDueForRenewal(withinDays, ct));

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdf(Guid id, CancellationToken ct)
    {
        var result = await _pdfBuilder.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, contractNumber) = result.Value;
        return File(pdf, "application/pdf", $"{contractNumber}.pdf");
    }

    [HttpPost("{id:guid}/email")]
    public async Task<IActionResult> Email(Guid id, [FromBody] ContractEmailRequest request, CancellationToken ct)
    {
        await _emailSender.Send(_tenant.TenantId, id, request.RecipientEmail, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/send-for-signature")]
    public async Task<IActionResult> SendForSignature(Guid id, [FromBody] SendForSignatureRequest request, CancellationToken ct)
    {
        var contract = await _contracts.GetById(id, ct);
        if (contract is null) return NotFound();
        var orgName = await _orgDir.GetName(_tenant.TenantId, ct) ?? "Your Organisation";
        var token = await _contracts.CreateSigningToken(id, orgName, ct);
        await _emailSender.SendSigningLink(
            _tenant.TenantId,
            contract.ContractNumber, contract.Title, contract.PartyName,
            token, request.RecipientEmail, _frontendBase, ct);
        return Ok(new { token });
    }

    [HttpPost("{id:guid}/attachment")]
    [RequirePermission("Contract.View")]
    public async Task<IActionResult> UploadAttachment(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new DomainException("No file provided.");
        if (!file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase)
            && !file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("Only PDF files are allowed.");
        if (file.Length > 20 * 1024 * 1024)
            throw new DomainException("File size must not exceed 20 MB.");

        var contract = await _contracts.GetById(id, ct);
        if (contract is null) return NotFound();

        Directory.CreateDirectory(_uploadsDir);
        var filePath = Path.Combine(_uploadsDir, $"{id}.pdf");
        await using (var stream = System.IO.File.Create(filePath))
            await file.CopyToAsync(stream, ct);

        await _contracts.SaveAttachmentState(id, true, ct);
        return Ok(new { hasAttachment = true });
    }

    [HttpDelete("{id:guid}/attachment")]
    [RequirePermission("Contract.View")]
    public async Task<IActionResult> RemoveAttachment(Guid id, CancellationToken ct)
    {
        var filePath = Path.Combine(_uploadsDir, $"{id}.pdf");
        if (System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);
        await _contracts.SaveAttachmentState(id, false, ct);
        return NoContent();
    }

    // ── Amendment tracking ────────────────────────────────────────────────────

    [HttpGet("{id:guid}/amendments")]
    public async Task<IActionResult> GetAmendments(Guid id, CancellationToken ct)
        => Ok(await _contracts.GetAmendments(id, ct));

    [HttpPost("{id:guid}/amend")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> Amend(Guid id, [FromBody] AmendContractRequest request, CancellationToken ct)
    {
        var amendmentId = await _contracts.AmendContract(id, _tenant.TenantId, request, ct);
        return Ok(new { id = amendmentId });
    }

    // ── Clause library ────────────────────────────────────────────────────────

    [HttpGet("clauses")]
    public async Task<IActionResult> GetClauses(CancellationToken ct)
        => Ok(await _contracts.GetAllClauses(ct));

    [HttpPost("clauses")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> CreateClause([FromBody] SaveClauseRequest request, CancellationToken ct)
        => Ok(new { id = await _contracts.CreateClause(_tenant.TenantId, request, ct) });

    [HttpPut("clauses/{id:guid}")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> UpdateClause(Guid id, [FromBody] SaveClauseRequest request, CancellationToken ct)
    {
        await _contracts.UpdateClause(id, request, ct);
        return NoContent();
    }

    [HttpDelete("clauses/{id:guid}")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> DeleteClause(Guid id, CancellationToken ct)
    {
        await _contracts.DeleteClause(id, ct);
        return NoContent();
    }

    // ── Bulk generation ───────────────────────────────────────────────────────

    [HttpPost("bulk")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> BulkCreate([FromBody] BulkCreateContractsRequest request, CancellationToken ct)
    {
        var ids = await _contracts.BulkCreate(_tenant.TenantId, request, ct);
        return Ok(new { count = ids.Count, ids });
    }

    // ── Sales/HR integration ──────────────────────────────────────────────────

    [HttpPost("from-sales-order/{orderId:guid}")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> CreateFromSalesOrder(Guid orderId, CancellationToken ct)
    {
        var order = await _sales.GetOrder(orderId, ct);
        if (order is null) return NotFound("Sales order not found.");
        var total = order.Lines.Sum(l => l.Qty * l.UnitPrice);
        var req = new CreateContractRequest(
            Title: $"Service Agreement — {order.CustomerName}",
            PartyType: "Customer",
            PartyId: null,
            PartyName: order.CustomerName,
            ContractType: "Service",
            StartDate: order.OrderDate,
            EndDate: null,
            Value: total,
            RenewalAlertDays: 30,
            Notes: order.Notes,
            Lines: order.Lines.Select(l => new ContractLineRequest(l.ProductName, l.Qty, l.UnitPrice)).ToList()
        );
        var id = await _contracts.Create(_tenant.TenantId, req, ct);
        return Ok(new { id });
    }

    [HttpPost("from-employee/{employeeId:guid}")]
    [RequirePermission("Contract.Manage")]
    public async Task<IActionResult> CreateFromEmployee(Guid employeeId, CancellationToken ct)
    {
        var emp = await _employees.GetById(employeeId, ct);
        if (emp is null) return NotFound("Employee not found.");
        var req = new CreateContractRequest(
            Title: $"Employment Contract — {emp.FirstName} {emp.LastName}",
            PartyType: "Employee",
            PartyId: employeeId,
            PartyName: $"{emp.FirstName} {emp.LastName}",
            ContractType: "Employment",
            StartDate: emp.DateOfJoining.ToDateTime(TimeOnly.MinValue),
            EndDate: null,
            Value: 0,
            RenewalAlertDays: 30,
            Notes: null,
            Lines: []
        );
        var id = await _contracts.Create(_tenant.TenantId, req, ct);
        return Ok(new { id });
    }
}
