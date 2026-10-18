using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace ERP.Platform.Billing;

public class RazorpayClient
{
    private readonly HttpClient _http;
    private readonly string _keyId;
    private readonly string _keySecret;
    private readonly string _webhookSecret;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public RazorpayClient(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _keyId = configuration["Razorpay:KeyId"] ?? throw new InvalidOperationException("Razorpay:KeyId not configured");
        _keySecret = configuration["Razorpay:KeySecret"] ?? throw new InvalidOperationException("Razorpay:KeySecret not configured");
        _webhookSecret = configuration["Razorpay:WebhookSecret"] ?? "";
    }

    public string KeyId => _keyId;

    public async Task<RazorpayOrderResponse> CreateOrderAsync(decimal amountInRupees, string receipt, string? notes = null)
    {
        var payload = new
        {
            amount = (long)(amountInRupees * 100), // paise
            currency = "INR",
            receipt,
            notes = notes is not null ? new { description = notes } : null,
        };

        var request = new HttpRequestMessage(HttpMethod.Post, "orders")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOpts), Encoding.UTF8, "application/json"),
        };
        AddAuth(request);

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<RazorpayOrderResponse>(json, JsonOpts)!;
    }

    public bool VerifyPaymentSignature(string orderId, string paymentId, string signature)
    {
        var payload = $"{orderId}|{paymentId}";
        return VerifyHmac(payload, signature, _keySecret);
    }

    public bool VerifyWebhookSignature(string payload, string signature)
        => VerifyHmac(payload, signature, _webhookSecret);

    private static bool VerifyHmac(string data, string signature, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var bytes = Encoding.UTF8.GetBytes(data);
        var hash = HMACSHA256.HashData(key, bytes);
        var expected = Convert.ToHexString(hash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature));
    }

    private void AddAuth(HttpRequestMessage request)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_keyId}:{_keySecret}"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
    }
}

public record RazorpayOrderResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("amount")] long Amount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("status")] string Status);
