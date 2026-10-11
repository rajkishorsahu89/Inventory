using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Organisations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Module-agnostic AI report/summary endpoint. The frontend sends a moduleId,
// a prompt, and a context payload built from live data in that module. This
// controller checks the org's AiEnabled flag, builds a system prompt keyed to
// the module, and forwards the request to Anthropic's Messages API. The
// Claude API key never leaves the server.
[ApiController]
[Route("api/ai")]
[Authorize]
public class AiReportController : ControllerBase
{
    private readonly IOrganisationAiSettingsService _aiSettingsService;
    private readonly IAiReportHistoryService _historyService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUser;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AiReportController> _logger;

    public AiReportController(
        IOrganisationAiSettingsService aiSettingsService,
        IAiReportHistoryService historyService,
        ITenantContext tenantContext,
        ICurrentUserContext currentUser,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<AiReportController> logger)
    {
        _aiSettingsService = aiSettingsService;
        _historyService = historyService;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("report")]
    public async Task<IActionResult> GenerateReport(
        [FromBody] AiReportRequest request,
        CancellationToken cancellationToken)
    {
        var settings = await _aiSettingsService.Get(_tenantContext.TenantId, cancellationToken);
        if (settings is null || !settings.AiEnabled)
            return BadRequest(new { error = "AI features are not enabled for this organisation." });

        // If module-level restrictions exist, check this module is enabled
        if (settings.EnabledModules.Count > 0 &&
            !settings.EnabledModules.Contains(request.ModuleId, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = $"AI is not enabled for the {request.ModuleId.ToUpperInvariant()} module." });

        var apiKey = _configuration["Anthropic:ApiKey"];
        var model = _configuration["Anthropic:Model"] ?? "claude-3-5-haiku-20241022";

        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.StartsWith("REPLACE_"))
            return StatusCode(503, new { error = "AI service is not configured." });

        var systemPrompt = request.Mode == "summary"
            ? BuildSummarySystemPrompt(request.ModuleId)
            : BuildReportSystemPrompt(request.ModuleId);

        var userMessage = BuildUserMessage(request);

        var anthropicPayload = new
        {
            model,
            max_tokens = 2048,
            system = systemPrompt,
            messages = new[] { new { role = "user", content = userMessage } }
        };

        var httpClient = _httpClientFactory.CreateClient("Anthropic");
        httpClient.DefaultRequestHeaders.Clear();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var json = JsonSerializer.Serialize(anthropicPayload);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.SendAsync(httpRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Anthropic API call failed for module {ModuleId}", request.ModuleId);
            return StatusCode(502, new { error = "Could not reach the AI service." });
        }

        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Anthropic API error {Status}: {Body}", httpResponse.StatusCode, errorBody);

            // Try to extract Anthropic's own error message for the client
            string clientError;
            try
            {
                var errDoc = JsonDocument.Parse(errorBody);
                clientError = errDoc.RootElement.TryGetProperty("error", out var errEl)
                    ? errEl.TryGetProperty("message", out var msgEl) ? msgEl.GetString() ?? errorBody : errorBody
                    : errorBody;
            }
            catch { clientError = errorBody; }

            return StatusCode((int)httpResponse.StatusCode, new { error = clientError });
        }

        var responseJson = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        var anthropicResponse = JsonDocument.Parse(responseJson);
        var textContent = anthropicResponse.RootElement
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString() ?? "{}";

        // Parse the JSON Claude returns
        string parsedJson;
        try
        {
            var parsed = JsonDocument.Parse(textContent);
            parsedJson = textContent;
            if (request.Mode == "report")
                await TrySaveHistory(request, parsedJson, cancellationToken);
            return Ok(parsed.RootElement);
        }
        catch
        {
            // Claude occasionally wraps in markdown fences — strip them
            var stripped = textContent.Trim();
            if (stripped.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
                stripped = stripped[7..];
            if (stripped.StartsWith("```"))
                stripped = stripped[3..];
            if (stripped.EndsWith("```"))
                stripped = stripped[..^3];

            try
            {
                var parsed = JsonDocument.Parse(stripped.Trim());
                parsedJson = stripped.Trim();
                if (request.Mode == "report")
                    await TrySaveHistory(request, parsedJson, cancellationToken);
                return Ok(parsed.RootElement);
            }
            catch
            {
                _logger.LogWarning("Could not parse Claude response as JSON for module {ModuleId}", request.ModuleId);
                return StatusCode(502, new { error = "AI response was not valid JSON." });
            }
        }
    }

    [HttpGet("report/history")]
    public async Task<IActionResult> GetHistory([FromQuery] string? moduleId, [FromQuery] int limit = 10, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        var items = await _historyService.GetRecent(_tenantContext.TenantId, moduleId, limit, cancellationToken);
        return Ok(items);
    }

    private async Task TrySaveHistory(AiReportRequest request, string reportJson, CancellationToken cancellationToken)
    {
        try
        {
            await _historyService.Save(
                _tenantContext.TenantId,
                _currentUser.UserId,
                request.ModuleId,
                request.TemplateLabel,
                request.Prompt,
                reportJson,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save AI report history for module {ModuleId}", request.ModuleId);
        }
    }

    private static string BuildReportSystemPrompt(string moduleId)
    {
        var schema = """
            {
              "title": "string",
              "summary": "string (2-3 sentences)",
              "keyMetrics": [
                { "label": "string", "value": "string|number", "tone": "success|warning|danger|primary|neutral" }
              ],
              "sections": [
                { "heading": "string", "body": "string", "bullets": ["string"] }
              ],
              "recommendations": ["string"],
              "generatedAt": "ISO 8601 datetime string"
            }
            """;
        return $"You are an expert business analyst generating structured JSON reports for an ERP system.\n" +
               $"Module: {moduleId.ToUpperInvariant()}\n\n" +
               "Always respond with ONLY valid JSON matching this exact schema (no prose, no markdown fences):\n" +
               schema + "\n\n" +
               "Base all analysis on the context data provided. Be concise, specific, and actionable.\n" +
               "Use Indian number formats (Cr, L, K) for currency. generatedAt should be today's UTC date/time.";
    }

    private static string BuildSummarySystemPrompt(string moduleId)
    {
        var schema = """{ "headline": "string (max 10 words)", "body": "string (2-4 sentences)" }""";
        return $"You are a concise business analyst for an ERP system.\n" +
               $"Module: {moduleId.ToUpperInvariant()}\n\n" +
               "Always respond with ONLY valid JSON (no prose, no markdown fences):\n" +
               schema + "\n\n" +
               "Be direct and specific. Base all analysis on the context data provided.";
    }

    private static string BuildUserMessage(AiReportRequest request)
    {
        var contextJson = JsonSerializer.Serialize(request.Context, new JsonSerializerOptions { WriteIndented = true });
        return $"Prompt: {request.Prompt}\n\nData context:\n{contextJson}";
    }
}

public record AiReportRequest(
    [property: JsonPropertyName("moduleId")] string ModuleId,
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("context")] JsonElement Context,
    [property: JsonPropertyName("mode")] string Mode,
    [property: JsonPropertyName("templateLabel")] string? TemplateLabel = null);
