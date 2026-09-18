using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.Contacts.GetContacts;
using ERP.Modules.Crm.Application.Leads.GetLeads;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Platform.Entitlement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Cross-module composition — deliberately at the API layer, not folded into any
// one module's Application project, same reasoning as the Documents/*Builder
// classes: a module's Application layer only ever knows about its own Domain, so
// "search everything the caller can see" has to live somewhere that can see every
// module at once. Each category is gated by the same module + permission checks
// its own controller already enforces ([RequireModule]/[RequirePermission]) —
// checked explicitly here since this endpoint isn't behind either attribute
// itself (it legitimately spans more than one module/permission).
[ApiController]
[Route("api/search")]
[Authorize]
public class SearchController : ControllerBase
{
    private const int MaxResultsPerCategory = 5;

    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IEntitlementService _entitlementService;

    public SearchController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, IEntitlementService entitlementService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _entitlementService = entitlementService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SearchResultDto>>> Search([FromQuery] string? q, CancellationToken cancellationToken)
    {
        var term = q?.Trim() ?? "";
        if (term.Length < 2)
            return Ok(Array.Empty<SearchResultDto>());

        var results = new List<SearchResultDto>();

        if (await _entitlementService.HasModule(_tenantContext.TenantId, "HR", cancellationToken)
            && await HasPermission("Employee.View", cancellationToken))
        {
            var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
            results.AddRange(employees
                .Where(e => Matches(term, e.FirstName, e.LastName, e.Email))
                .Take(MaxResultsPerCategory)
                .Select(e => new SearchResultDto("Employee", e.Id, $"{e.FirstName} {e.LastName}", e.Email)));
        }

        if (await _entitlementService.HasModule(_tenantContext.TenantId, "CRM", cancellationToken))
        {
            if (await HasPermission("Lead.View", cancellationToken))
            {
                var leads = await _mediator.Send(new GetLeadsQuery(), cancellationToken);
                results.AddRange(leads
                    .Where(l => Matches(term, l.FirstName, l.LastName, l.Company, l.Email))
                    .Take(MaxResultsPerCategory)
                    .Select(l => new SearchResultDto("Lead", l.Id, $"{l.FirstName} {l.LastName}", l.Company)));
            }

            if (await HasPermission("Contact.View", cancellationToken))
            {
                var contacts = await _mediator.Send(new GetContactsQuery(), cancellationToken);
                results.AddRange(contacts
                    .Where(c => Matches(term, c.FirstName, c.LastName, c.CompanyName, c.Email))
                    .Take(MaxResultsPerCategory)
                    .Select(c => new SearchResultDto("Contact", c.Id, $"{c.FirstName} {c.LastName}", c.CompanyName)));
            }

            if (await HasPermission("Opportunity.View", cancellationToken))
            {
                var opportunities = await _mediator.Send(new GetOpportunitiesQuery(), cancellationToken);
                results.AddRange(opportunities
                    .Where(o => Matches(term, o.Title))
                    .Take(MaxResultsPerCategory)
                    .Select(o => new SearchResultDto("Opportunity", o.Id, o.Title, $"{o.EstimatedValue:C0}")));
            }
        }

        return Ok(results);
    }

    private Task<bool> HasPermission(string permissionCode, CancellationToken cancellationToken)
        => _entitlementService.HasPermission(_currentUserContext.UserId, _tenantContext.TenantId, permissionCode, cancellationToken);

    private static bool Matches(string term, params string?[] fields)
        => fields.Any(f => f is not null && f.Contains(term, StringComparison.OrdinalIgnoreCase));
}

public record SearchResultDto(string Type, Guid Id, string Title, string Subtitle);
