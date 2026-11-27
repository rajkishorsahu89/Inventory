using ERP.Modules.Subscriptions.Application;

namespace ERP.Modules.Subscriptions.Infrastructure.Persistence;

public class NoOpPaymentGateway : IPaymentGatewayService
{
    public Task<(bool Success, string? GatewayPaymentId, string? Error)> ChargeAsync(
        string customerEmail, decimal amount, string description, CancellationToken ct)
        => Task.FromResult((false, (string?)null, (string?)"No payment gateway configured."));
}
