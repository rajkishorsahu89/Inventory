using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Pipeline;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers.Crm;

// Pipeline configuration endpoints: manage the checklist items that gate
// moving an opportunity from one stage to the next. Each stage can have
// any number of items; IsRequired=true blocks the advance until the
// salesperson acknowledges the item in the UI.
[ApiController]
[Route("api/crm/pipeline")]
[Authorize]
[RequireModule("CRM")]
public class PipelineController : ControllerBase
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PipelineController(CrmDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    // Returns all checklist items for all stages (or one stage if the query param is provided).
    [HttpGet("stage-exit-criteria")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<StageExitCriteriaDto>>> GetAll(
        [FromQuery] string? stage, CancellationToken cancellationToken)
    {
        var query = _db.StageExitCriteria.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(stage))
            query = query.Where(s => s.Stage == stage);

        var items = await query
            .OrderBy(s => s.Stage).ThenBy(s => s.SortOrder)
            .Select(s => new StageExitCriteriaDto(s.Id, s.Stage, s.ItemText, s.IsRequired, s.SortOrder))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    // Replaces all checklist items for a stage with the provided list (upsert-style —
    // deletes removed items, creates new ones). Use an empty array to clear a stage.
    [HttpPut("stage-exit-criteria/{stage}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SetForStage(string stage, [FromBody] IReadOnlyList<UpsertStageExitCriteriaItem> items, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(stage))
            return BadRequest("Stage is required.");

        var existing = await _db.StageExitCriteria
            .Where(s => s.Stage == stage)
            .ToListAsync(cancellationToken);

        _db.StageExitCriteria.RemoveRange(existing);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.IsNullOrWhiteSpace(item.ItemText)) continue;
            _db.StageExitCriteria.Add(StageExitCriteria.Create(_tenantContext.TenantId, stage, item.ItemText, item.IsRequired, i));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public record StageExitCriteriaDto(Guid Id, string Stage, string ItemText, bool IsRequired, int SortOrder);
public record UpsertStageExitCriteriaItem(string ItemText, bool IsRequired);
