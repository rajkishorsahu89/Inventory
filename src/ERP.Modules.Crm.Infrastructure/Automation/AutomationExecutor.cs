using ERP.Modules.Crm.Application.Activities.LogActivityForLead;
using ERP.Modules.Crm.Application.Automation;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.Opportunities.AdvanceOpportunityStage;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Automation;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Automation;

public class AutomationExecutor : IAutomationExecutor
{
    private readonly CrmDbContext _db;
    private readonly IMessageDeliveryService _delivery;
    private readonly IMediator _mediator;
    private readonly ILogger<AutomationExecutor> _log;

    public AutomationExecutor(CrmDbContext db, IMessageDeliveryService delivery, IMediator mediator, ILogger<AutomationExecutor> log)
    {
        _db = db;
        _delivery = delivery;
        _mediator = mediator;
        _log = log;
    }

    public async Task TriggerOnInboundAsync(Conversation conversation, bool isNew, string messageBody, CancellationToken ct, string? buttonPayload = null)
    {
        var channelName = conversation.Channel.ToString();
        _log.LogInformation("Automation: TriggerOnInboundAsync conv={ConvId} tenant={TenantId} channel={Channel} isNew={IsNew} buttonPayload={ButtonPayload}",
            conversation.Id, conversation.TenantId, channelName, isNew, buttonPayload);

        // If a text reply (not a button click) comes in and StopOnReply flows are pending, cancel them
        if (!isNew && buttonPayload is null)
        {
            var toCancel = await _db.PendingAutomationSteps
                .Where(p => p.ConversationId == conversation.Id && !p.Cancelled && p.ProcessedAt == null)
                .Join(_db.AutomationFlows.Where(f => f.StopOnReply),
                    p => p.FlowId, f => f.Id, (p, _) => p)
                .ToListAsync(ct);
            foreach (var p in toCancel) p.Cancel();
        }

        var activeFlows = await _db.AutomationFlows
            .IgnoreQueryFilters()
            .Where(f => f.TenantId == conversation.TenantId && f.Channel == channelName && f.Status == "Active")
            .Include(f => f.Steps)
            .ToListAsync(ct);

        _log.LogInformation("Automation: found {Count} active {Channel} flows for tenant {TenantId}",
            activeFlows.Count, channelName, conversation.TenantId);

        foreach (var flow in activeFlows)
        {
            var triggered = IsTriggered(flow, isNew, messageBody, buttonPayload);
            _log.LogInformation("Automation: flow={FlowId} name={Name} trigger={Trigger} triggered={Triggered}",
                flow.Id, flow.Name, flow.TriggerType, triggered);
            if (!triggered) continue;

            flow.RecordRun();
            _db.AutomationFlowTriggerLogs.Add(
                AutomationFlowTriggerLog.Record(conversation.TenantId, flow.Id, conversation.Id, flow.TriggerType));
            await ExecuteStepsAsync(flow, conversation, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task TriggerNoReplyFlowAsync(AutomationFlow flow, Conversation conversation, CancellationToken ct)
    {
        flow.RecordRun();
        _db.AutomationFlowTriggerLogs.Add(
            AutomationFlowTriggerLog.Record(conversation.TenantId, flow.Id, conversation.Id, "NoReply"));
        await ExecuteStepsAsync(flow, conversation, ct);
        await _db.SaveChangesAsync(ct);
    }

    private static bool IsTriggered(AutomationFlow flow, bool isNew, string body, string? buttonPayload) =>
        flow.TriggerType switch
        {
            "NewConversation" => isNew,
            "KeywordReceived" => !string.IsNullOrEmpty(flow.TriggerKeyword) &&
                                  body.Contains(flow.TriggerKeyword, StringComparison.OrdinalIgnoreCase),
            "ButtonReplied"  => !string.IsNullOrEmpty(flow.TriggerButtonPayload) && buttonPayload != null &&
                                  string.Equals(buttonPayload, flow.TriggerButtonPayload, StringComparison.OrdinalIgnoreCase),
            "ListReplied"    => !string.IsNullOrEmpty(flow.TriggerButtonPayload) && buttonPayload != null &&
                                  string.Equals(buttonPayload, flow.TriggerButtonPayload, StringComparison.OrdinalIgnoreCase),
            _ => false
        };

    private async Task ExecuteStepsAsync(AutomationFlow flow, Conversation conversation, CancellationToken ct)
    {
        var steps = flow.Steps.OrderBy(s => s.Order).ToList();
        var delayAccumulated = 0;

        foreach (var step in steps)
        {
            if (step.ActionType == "Wait")
            {
                delayAccumulated += step.WaitMinutes ?? 0;
                continue;
            }

            if (delayAccumulated > 0)
            {
                // Schedule remaining steps after the accumulated wait
                var pending = PendingAutomationStep.Schedule(
                    conversation.TenantId, flow.Id, conversation.Id,
                    conversation.ExternalId, conversation.Channel.ToString(),
                    step.Order, step.ActionType, step.TemplateId, step.MessageBody,
                    step.AgentId, step.AgentName, step.LabelId, step.LabelName,
                    step.StageId, step.TaskTitle, DateTime.UtcNow.AddMinutes(delayAccumulated));
                _db.PendingAutomationSteps.Add(pending);
                continue;
            }

            await ExecuteSingleStepAsync(conversation.TenantId, conversation.ExternalId,
                conversation.Channel, conversation.Id, step.ActionType,
                step.TemplateId, step.MessageBody, step.AgentId, step.AgentName,
                step.LabelId, step.LabelName, step.StageId, step.TaskTitle,
                step.ListButtonText, step.ListSectionsJson, ct);
        }
    }

    internal async Task ExecuteSingleStepAsync(
        Guid tenantId, string externalId, Channel channel, Guid conversationId,
        string actionType, string? templateId, string? messageBody,
        string? agentId, string? agentName, string? labelId, string? labelName,
        string? stageId, string? taskTitle,
        string? listButtonText, string? listSectionsJson,
        CancellationToken ct)
    {
        _log.LogInformation("Automation: executing step action={Action} conv={ConvId}", actionType, conversationId);
        try
        {
            switch (actionType)
            {
                case "SendTemplate":
                    if (templateId is null)
                    {
                        _log.LogWarning("Automation: SendTemplate skipped — templateId is null for conv={ConvId}", conversationId);
                    }
                    else if (!Guid.TryParse(templateId, out var tid))
                    {
                        _log.LogWarning("Automation: SendTemplate skipped — templateId '{TemplateId}' is not a valid GUID for conv={ConvId}", templateId, conversationId);
                    }
                    else
                    {
                        var tmpl = await _db.WhatsAppMessageTemplates.FindAsync([tid], ct);
                        if (tmpl is not null)
                        {
                            var (extId, err) = await _delivery.DeliverAsync(channel, externalId, tmpl.BodyText, tenantId,
                                null, null, tmpl.Name, tmpl.Language, ct);
                            _log.LogInformation("Automation: SendTemplate result externalId={ExtId} error={Error}", extId, err);
                        }
                        else
                        {
                            _log.LogWarning("Automation: SendTemplate skipped — template id={TemplateId} not found in DB for conv={ConvId}", templateId, conversationId);
                        }
                    }
                    break;

                case "SendMessage":
                case "ReplyToComment":
                    if (!string.IsNullOrWhiteSpace(messageBody))
                    {
                        var (extId, err) = await _delivery.DeliverAsync(channel, externalId, messageBody, tenantId,
                            null, null, null, null, ct);
                        _log.LogInformation("Automation: SendMessage result externalId={ExtId} error={Error}", extId, err);
                    }
                    break;

                case "SendInteractiveList":
                    if (!string.IsNullOrWhiteSpace(messageBody) && !string.IsNullOrWhiteSpace(listButtonText) && !string.IsNullOrWhiteSpace(listSectionsJson))
                    {
                        var (extId, err) = await _delivery.DeliverInteractiveListAsync(
                            channel, externalId, messageBody, listButtonText, listSectionsJson, tenantId, ct);
                        _log.LogInformation("Automation: SendInteractiveList result externalId={ExtId} error={Error}", extId, err);
                    }
                    else _log.LogWarning("Automation: SendInteractiveList skipped — missing body/buttonText/sections for conv={ConvId}", conversationId);
                    break;

                case "AssignAgent":
                    if (agentId is not null && Guid.TryParse(agentId, out var aid))
                    {
                        var conv = await _db.Conversations.FindAsync([conversationId], ct);
                        conv?.Assign(aid, agentName ?? "");
                    }
                    break;

                case "AddLabel":
                    if (labelId is not null && Guid.TryParse(labelId, out var lid))
                    {
                        var conv = await _db.Conversations
                            .Include(c => c.Labels)
                            .SingleOrDefaultAsync(c => c.Id == conversationId, ct);
                        var label = await _db.ConversationLabels.FindAsync([lid], ct);
                        if (conv is not null && label is not null)
                            conv.AddLabel(label);
                    }
                    break;

                case "MoveStage":
                    await HandleMoveStageAsync(conversationId, ct);
                    break;

                case "CreateTask":
                    await HandleCreateTaskAsync(conversationId, taskTitle, ct);
                    break;
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Automation step {Action} for conversation {Id} failed.", actionType, conversationId);
        }
    }

    private async Task HandleMoveStageAsync(Guid conversationId, CancellationToken ct)
    {
        var conv = await _db.Conversations.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == conversationId, ct);
        if (conv?.ContactId is null) return;

        // Find the latest open opportunity linked to this contact
        var opp = await _db.Opportunities
            .Where(o => o.ContactId == conv.ContactId &&
                        o.Stage != Domain.Opportunities.OpportunityStage.Won &&
                        o.Stage != Domain.Opportunities.OpportunityStage.Lost)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (opp is not null)
            await _mediator.Send(new AdvanceOpportunityStageCommand(opp.Id), ct);
    }

    private async Task HandleCreateTaskAsync(Guid conversationId, string? taskTitle, CancellationToken ct)
    {
        var conv = await _db.Conversations.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == conversationId, ct);
        if (conv?.LeadId is null) return;

        await _mediator.Send(new LogActivityForLeadCommand(
            conv.LeadId.Value,
            ActivityType.Note,
            taskTitle ?? "Automation follow-up task",
            DateTime.UtcNow,
            taskTitle), ct);
    }
}
