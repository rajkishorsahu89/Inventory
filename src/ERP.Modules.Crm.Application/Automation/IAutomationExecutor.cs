using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Application.Automation;

public interface IAutomationExecutor
{
    Task TriggerOnInboundAsync(
        Conversation conversation,
        bool isNew,
        string messageBody,
        CancellationToken ct,
        string? buttonPayload = null);
}
