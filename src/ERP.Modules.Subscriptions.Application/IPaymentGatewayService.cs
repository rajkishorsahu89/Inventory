namespace ERP.Modules.Subscriptions.Application;

public interface IPaymentGatewayService
{
    Task<(bool Success, string? GatewayPaymentId, string? Error)> ChargeAsync(
        string customerEmail, decimal amount, string description, CancellationToken ct);
}
