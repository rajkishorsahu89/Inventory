using System.Security.Claims;
using System.Text.Encodings.Web;
using ERP.BuildingBlocks.Devices;
using ERP.Modules.HR.Application.BiometricDevices.ValidateDeviceToken;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ERP.Api.Authentication;

// A fourth "identity kind" alongside the three JWT schemes in Program.cs, but
// deliberately not JWT-shaped itself — see the biometric-devices plan's decision 1
// for why (unattended hardware, needs instant revocation, no refresh flow). Reaches
// HR's data only via IMediator + ValidateDeviceTokenQuery, never HrDbContext
// directly, matching the same cross-module rule every ERP.Api document/file
// builder already follows.
public class DeviceTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IMediator _mediator;

    public DeviceTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMediator mediator)
        : base(options, logger, encoder)
    {
        _mediator = mediator;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var rawToken = header["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(rawToken))
            return AuthenticateResult.NoResult();

        var identity = await _mediator.Send(new ValidateDeviceTokenQuery(DeviceToken.Hash(rawToken)));
        if (identity is null || !identity.IsEnabled)
            return AuthenticateResult.Fail("Invalid or revoked device token.");

        var claims = new[]
        {
            new Claim("tid", identity.TenantId.ToString()),
            new Claim("device_id", identity.DeviceId.ToString())
        };
        var claimsIdentity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(claimsIdentity), Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }
}
