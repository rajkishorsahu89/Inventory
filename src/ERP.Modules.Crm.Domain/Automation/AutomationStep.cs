using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Automation;

public class AutomationStep : Entity
{
    public Guid FlowId { get; private set; }
    public int Order { get; private set; }
    public string ActionType { get; private set; } = null!;
    public string? TemplateId { get; private set; }
    public string? TemplateName { get; private set; }
    public string? MessageBody { get; private set; }
    public int? WaitMinutes { get; private set; }
    public string? AgentId { get; private set; }
    public string? AgentName { get; private set; }
    public string? StageId { get; private set; }
    public string? StageName { get; private set; }
    public string? LabelId { get; private set; }
    public string? LabelName { get; private set; }
    public string? TaskTitle { get; private set; }
    public string? ListButtonText { get; private set; }
    public string? ListSectionsJson { get; private set; }

    private AutomationStep() { }

    public static AutomationStep Create(Guid tenantId, Guid flowId, int order, string actionType,
        string? templateId, string? templateName, string? messageBody, int? waitMinutes,
        string? agentId, string? agentName, string? stageId, string? stageName,
        string? labelId, string? labelName, string? taskTitle,
        string? listButtonText = null, string? listSectionsJson = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FlowId = flowId,
        Order = order,
        ActionType = actionType,
        TemplateId = templateId,
        TemplateName = templateName,
        MessageBody = messageBody,
        WaitMinutes = waitMinutes,
        AgentId = agentId,
        AgentName = agentName,
        StageId = stageId,
        StageName = stageName,
        LabelId = labelId,
        LabelName = labelName,
        TaskTitle = taskTitle,
        ListButtonText = listButtonText,
        ListSectionsJson = listSectionsJson,
    };
}
