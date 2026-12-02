using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ERP.Platform.Organisations;
using ERP.Platform.Persistence;
using ERP.Platform.Sessions;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// OAuth2 / OIDC SSO flow for ERP user logins.
//
// Flow:
//   1. Frontend calls GET /api/public/auth/sso/check?domain=acme.com
//      → returns list of enabled providers for that email domain.
//   2. Frontend sends user to GET /api/public/auth/sso/redirect?provider=google&orgId=<guid>
//      → builds the authorization URL and 302-redirects the browser there.
//   3. Provider redirects back to GET /api/public/auth/sso/callback?code=...&state=...
//      → exchanges code, resolves the user, issues a standard ERP JWT and
//        redirects the browser to /auth/sso-complete?token=... so the Angular
//        app can store the token and navigate into the shell.
//
// The state parameter is base64-encoded JSON: { provider, orgId }.
// The redirect URI registered with both providers must be:
//   <AppBaseUrl>/api/public/auth/sso/callback
// where AppBaseUrl is set in appsettings.json (e.g. "https://app.example.com").
public static class SsoAuthEndpoint
{
    public static void MapSsoAuthEndpoint(this WebApplication app)
    {
        // ── 1. Check which SSO providers are configured for a domain ──────────
        app.MapGet("/api/public/auth/sso/check", async (
            string domain,
            ISsoConfigurationService ssoService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(domain))
                return Results.BadRequest("domain is required.");

            var config = await ssoService.FindForDomain(domain.Trim().ToLowerInvariant(), cancellationToken);
            if (config is null)
                return Results.Ok(new { ssoEnabled = false, providers = Array.Empty<string>() });

            return Results.Ok(new
            {
                ssoEnabled = true,
                providers = new[] { config.Provider },
                orgId = config.OrganisationId
            });
        });

        // ── 2. Build the OAuth2 authorization URL and redirect ─────────────────
        app.MapGet("/api/public/auth/sso/redirect", async (
            string provider,
            Guid orgId,
            IConfiguration configuration,
            ISsoConfigurationService ssoService,
            CancellationToken cancellationToken) =>
        {
            var configs = await ssoService.GetForOrg(orgId, cancellationToken);
            var config = configs.FirstOrDefault(c =>
                c.Provider.Equals(provider, StringComparison.OrdinalIgnoreCase) && c.IsEnabled);

            if (config is null)
                return Results.BadRequest("SSO is not configured for this organisation.");

            var appBaseUrl = configuration["AppBaseUrl"] ?? "http://localhost:5000";
            var redirectUri = $"{appBaseUrl}/api/public/auth/sso/callback";

            var stateJson = JsonSerializer.Serialize(new { provider = config.Provider, orgId = orgId.ToString() });
            var state = Convert.ToBase64String(Encoding.UTF8.GetBytes(stateJson));

            var authUrl = config.Provider switch
            {
                "google" => BuildGoogleAuthUrl(config.ClientId, redirectUri, state),
                "microsoft" => BuildMicrosoftAuthUrl(config.ClientId, config.AadTenantId ?? "common", redirectUri, state),
                _ => null
            };

            if (authUrl is null)
                return Results.BadRequest("Unsupported SSO provider.");

            return Results.Redirect(authUrl);
        });

        // ── 3. OAuth2 callback ─────────────────────────────────────────────────
        app.MapGet("/api/public/auth/sso/callback", async (
            HttpContext httpContext,
            string? code,
            string? state,
            string? error,
            IConfiguration configuration,
            ISsoConfigurationService ssoService,
            IUserService userService,
            IUserSessionService sessionService,
            PlatformDbContext db,
            CancellationToken cancellationToken) =>
        {
            var frontendBase = configuration["FrontendBaseUrl"] ?? configuration["AppBaseUrl"] ?? "http://localhost:4200";

            if (!string.IsNullOrEmpty(error))
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason={Uri.EscapeDataString(error)}");

            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=missing_code");

            // Decode state.
            SsoState? ssoState;
            try
            {
                var stateJson = Encoding.UTF8.GetString(Convert.FromBase64String(state));
                ssoState = JsonSerializer.Deserialize<SsoState>(stateJson);
            }
            catch
            {
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=invalid_state");
            }

            if (ssoState is null || !Guid.TryParse(ssoState.OrgId, out var orgId))
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=invalid_state");

            // Fetch the full entity so we have access to ClientSecret for the token exchange.
            var fullConfig = await db.SsoConfigurations
                .SingleOrDefaultAsync(c => c.OrganisationId == orgId
                    && c.Provider == ssoState.Provider
                    && c.IsEnabled, cancellationToken);

            if (fullConfig is null)
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=sso_not_configured");

            var appBaseUrl = configuration["AppBaseUrl"] ?? "http://localhost:5000";
            var redirectUri = $"{appBaseUrl}/api/public/auth/sso/callback";

            // Exchange code for ID token / user info.
            string? email;
            string? name;
            try
            {
                (email, name) = fullConfig.Provider switch
                {
                    "google" => await ExchangeGoogleCode(code, fullConfig.ClientId, fullConfig.ClientSecret, redirectUri),
                    "microsoft" => await ExchangeMicrosoftCode(code, fullConfig.ClientId, fullConfig.ClientSecret,
                        fullConfig.AadTenantId ?? "common", redirectUri),
                    _ => (null, null)
                };
            }
            catch
            {
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=token_exchange_failed");
            }

            if (string.IsNullOrEmpty(email))
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=no_email");

            // Find the ERP user for this org and email.
            var user = await db.Users
                .SingleOrDefaultAsync(u => u.OrganisationId == orgId
                    && u.Email == email.ToLowerInvariant()
                    && u.IsActive, cancellationToken);

            if (user is null)
                return Results.Redirect($"{frontendBase}/auth/sso-error?reason=user_not_found");

            user.RecordSuccessfulLogin();
            await db.SaveChangesAsync(cancellationToken);

            var session = await sessionService.Create(
                user.OrganisationId, user.Id,
                httpContext.Request.Headers.UserAgent.ToString(),
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);

            var branchIds = user.GetAllowedBranchIds();
            var claimsList = new List<Claim>
            {
                new("tid", user.OrganisationId.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new("sid", session.Id.ToString())
            };
            if (branchIds.Count > 0)
                claimsList.Add(new Claim("branch_scope", string.Join(',', branchIds)));

            var claims = claimsList;

            var token = JwtTokenIssuer.Issue(configuration, claims);
            var orgName = await db.Organisations
                .Where(o => o.Id == user.OrganisationId)
                .Select(o => o.Name)
                .SingleAsync(cancellationToken);

            // Redirect back to the frontend with the token so Angular can store it.
            var tokenEncoded = Uri.EscapeDataString(token);
            var orgIdEncoded = Uri.EscapeDataString(orgId.ToString());
            var orgNameEncoded = Uri.EscapeDataString(orgName);
            return Results.Redirect(
                $"{frontendBase}/auth/sso-complete?token={tokenEncoded}&orgId={orgIdEncoded}&orgName={orgNameEncoded}");
        });
    }

    private static string BuildGoogleAuthUrl(string clientId, string redirectUri, string state)
    {
        var scope = Uri.EscapeDataString("openid email profile");
        return $"https://accounts.google.com/o/oauth2/v2/auth" +
               $"?client_id={Uri.EscapeDataString(clientId)}" +
               $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
               $"&response_type=code" +
               $"&scope={scope}" +
               $"&state={Uri.EscapeDataString(state)}" +
               $"&access_type=online" +
               $"&prompt=select_account";
    }

    private static string BuildMicrosoftAuthUrl(string clientId, string tenantId, string redirectUri, string state)
    {
        var scope = Uri.EscapeDataString("openid email profile User.Read");
        return $"https://login.microsoftonline.com/{Uri.EscapeDataString(tenantId)}/oauth2/v2.0/authorize" +
               $"?client_id={Uri.EscapeDataString(clientId)}" +
               $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
               $"&response_type=code" +
               $"&scope={scope}" +
               $"&state={Uri.EscapeDataString(state)}" +
               $"&prompt=select_account";
    }

    private static async Task<(string? email, string? name)> ExchangeGoogleCode(
        string code, string clientId, string clientSecret, string redirectUri)
    {
        using var http = new HttpClient();
        var resp = await http.PostAsync("https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["redirect_uri"] = redirectUri,
                ["grant_type"] = "authorization_code"
            }));

        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var idToken = doc.RootElement.GetProperty("id_token").GetString() ?? "";

        // Parse ID token payload (we trust Google's signature for MVP; a production
        // system would validate the signature against Google's JWKS endpoint).
        var payload = idToken.Split('.')[1];
        var paddedPayload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var claims = JsonDocument.Parse(Convert.FromBase64String(paddedPayload));
        var email = claims.RootElement.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : null;
        var name = claims.RootElement.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
        return (email, name);
    }

    private static async Task<(string? email, string? name)> ExchangeMicrosoftCode(
        string code, string clientId, string clientSecret, string tenantId, string redirectUri)
    {
        using var http = new HttpClient();
        var resp = await http.PostAsync(
            $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["redirect_uri"] = redirectUri,
                ["grant_type"] = "authorization_code",
                ["scope"] = "openid email profile"
            }));

        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var idToken = doc.RootElement.GetProperty("id_token").GetString() ?? "";

        var payload = idToken.Split('.')[1];
        var paddedPayload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var claims = JsonDocument.Parse(Convert.FromBase64String(paddedPayload));
        var email = claims.RootElement.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : null;
        var upn = claims.RootElement.TryGetProperty("upn", out var upnProp) ? upnProp.GetString() : null;
        var name = claims.RootElement.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
        return (email ?? upn, name);
    }

    private sealed record SsoState(
        [property: System.Text.Json.Serialization.JsonPropertyName("provider")] string Provider,
        [property: System.Text.Json.Serialization.JsonPropertyName("orgId")] string OrgId);
}
