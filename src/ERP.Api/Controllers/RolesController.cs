using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Role/permission management for the logged-in org — list roles (with their
// granted permission codes), create a custom role, and grant/revoke individual
// permissions. Gated by [RequirePermission("User.Manage")], the same permission
// that gates team/user management on UsersController — managing who can do what
// is part of the same "org admin" surface, and reusing it avoids yet another
// permission code that would need backfilling onto existing orgs' Admin role.
[ApiController]
[Route("api/roles")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly ITenantContext _tenantContext;

    public RolesController(IRoleService roleService, ITenantContext tenantContext)
    {
        _roleService = roleService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<IReadOnlyList<RoleSummary>>> List(CancellationToken cancellationToken)
        => Ok(await _roleService.GetForOrganisation(_tenantContext.TenantId, cancellationToken));

    [HttpGet("permissions")]
    [RequirePermission("User.Manage")]
    public ActionResult<IReadOnlyList<string>> GetAllPermissionCodes()
        => Ok(PermissionCatalog.All);

    [HttpPost]
    [RequirePermission("User.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateRoleRequest request, CancellationToken cancellationToken)
        => Ok(await _roleService.Create(_tenantContext.TenantId, request.Name, cancellationToken));

    [HttpPost("{id:guid}/permissions/{code}")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> Grant(Guid id, string code, CancellationToken cancellationToken)
    {
        await _roleService.Grant(_tenantContext.TenantId, id, code, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/permissions/{code}")]
    [RequirePermission("User.Manage")]
    public async Task<IActionResult> Revoke(Guid id, string code, CancellationToken cancellationToken)
    {
        await _roleService.Revoke(_tenantContext.TenantId, id, code, cancellationToken);
        return NoContent();
    }
}

public record CreateRoleRequest(string Name);
