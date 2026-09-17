using ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;
using ERP.Modules.HR.Application.BiometricDevices.GetDevice;
using ERP.Modules.HR.Application.BiometricDevices.GetMappingsForDevice;
using ERP.Modules.HR.Application.BiometricDevices.GetUnmappedPunchesForDevice;
using ERP.Modules.HR.Application.BiometricDevices.MapEmployeeToDevice;
using ERP.Modules.HR.Application.BiometricDevices.PullSync;
using ERP.Modules.HR.Application.BiometricDevices.RegenerateDeviceToken;
using ERP.Modules.HR.Application.BiometricDevices.RegisterDevice;
using ERP.Modules.HR.Application.BiometricDevices.SetDeviceEnabled;
using ERP.Modules.HR.Application.BiometricDevices.SetVendorApiCredential;
using ERP.Modules.HR.Application.BiometricDevices.UnmapEmployee;
using ERP.Modules.HR.Application.BiometricDevices.UpdateDevice;
using ERP.Modules.HR.Domain.BiometricDevices;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/biometric-devices")]
[Authorize]
[RequireModule("HR")]
public class BiometricDevicesController : ControllerBase
{
    private readonly IMediator _mediator;

    public BiometricDevicesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("BiometricDevice.View")]
    public async Task<ActionResult<IReadOnlyList<BiometricDeviceDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllDevicesQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("BiometricDevice.View")]
    public async Task<ActionResult<BiometricDeviceDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var device = await _mediator.Send(new GetDeviceQuery(id), cancellationToken);
        return device is null ? NotFound() : Ok(device);
    }

    [HttpPost]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<ActionResult<RegisterDeviceResult>> Register(RegisterDeviceCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateDeviceRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateDeviceCommand(id, request.Label, request.BranchId, request.SyncMode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/enable")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<IActionResult> Enable(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetDeviceEnabledCommand(id, true), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/disable")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetDeviceEnabledCommand(id, false), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/regenerate-token")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<ActionResult<RegenerateTokenResponse>> RegenerateToken(Guid id, CancellationToken cancellationToken)
    {
        var rawToken = await _mediator.Send(new RegenerateDeviceTokenCommand(id), cancellationToken);
        return Ok(new RegenerateTokenResponse(rawToken));
    }

    [HttpPut("{id:guid}/vendor-credential")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<IActionResult> SetVendorCredential(Guid id, SetVendorCredentialRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetVendorApiCredentialCommand(id, request.VendorApiCredential), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/sync-now")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<ActionResult<PullSyncResult>> SyncNow(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new SyncDeviceNowCommand(id), cancellationToken));

    [HttpGet("{id:guid}/mappings")]
    [RequirePermission("BiometricDevice.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDeviceMappingDto>>> GetMappings(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMappingsForDeviceQuery(id), cancellationToken));

    [HttpGet("{id:guid}/unmapped-punches")]
    [RequirePermission("BiometricDevice.View")]
    public async Task<ActionResult<IReadOnlyList<UnmappedPunchSummaryDto>>> GetUnmappedPunches(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetUnmappedPunchesForDeviceQuery(id), cancellationToken));

    [HttpPost("{id:guid}/mappings")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<ActionResult<Guid>> AddMapping(Guid id, AddMappingRequest request, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new MapEmployeeToDeviceCommand(id, request.EmployeeId, request.DeviceUserId), cancellationToken));

    [HttpDelete("{id:guid}/mappings/{mappingId:guid}")]
    [RequirePermission("BiometricDevice.Manage")]
    public async Task<IActionResult> RemoveMapping(Guid id, Guid mappingId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UnmapEmployeeCommand(mappingId), cancellationToken);
        return NoContent();
    }
}

public record UpdateDeviceRequest(string Label, Guid? BranchId, BiometricDeviceSyncMode SyncMode);

public record RegenerateTokenResponse(string RawToken);

public record AddMappingRequest(Guid EmployeeId, string DeviceUserId);

public record SetVendorCredentialRequest(string? VendorApiCredential);
