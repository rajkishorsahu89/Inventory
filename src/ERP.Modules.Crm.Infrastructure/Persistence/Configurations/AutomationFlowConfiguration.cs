using ERP.Modules.Crm.Domain.Automation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class AutomationFlowConfiguration : IEntityTypeConfiguration<AutomationFlow>
{
    public void Configure(EntityTypeBuilder<AutomationFlow> builder)
    {
        builder.ToTable("AutomationFlows");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Channel).HasMaxLength(50).IsRequired();
        builder.Property(f => f.Name).HasMaxLength(200).IsRequired();
        builder.Property(f => f.Description).HasMaxLength(1000);
        builder.Property(f => f.Status).HasMaxLength(50).IsRequired();
        builder.Property(f => f.TriggerType).HasMaxLength(100).IsRequired();
        builder.Property(f => f.TriggerKeyword).HasMaxLength(200);
        builder.Property(f => f.TriggerButtonPayload).HasMaxLength(500);
        builder.HasMany(f => f.Steps).WithOne().HasForeignKey(s => s.FlowId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(f => f.TenantId);
        builder.HasIndex(f => new { f.TenantId, f.Channel });
    }
}

public class AutomationStepConfiguration : IEntityTypeConfiguration<AutomationStep>
{
    public void Configure(EntityTypeBuilder<AutomationStep> builder)
    {
        builder.ToTable("AutomationSteps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.ActionType).HasMaxLength(100).IsRequired();
        builder.Property(s => s.TemplateId).HasMaxLength(100);
        builder.Property(s => s.TemplateName).HasMaxLength(200);
        builder.Property(s => s.MessageBody).HasMaxLength(4000);
        builder.Property(s => s.AgentId).HasMaxLength(100);
        builder.Property(s => s.AgentName).HasMaxLength(200);
        builder.Property(s => s.StageId).HasMaxLength(100);
        builder.Property(s => s.StageName).HasMaxLength(200);
        builder.Property(s => s.LabelId).HasMaxLength(100);
        builder.Property(s => s.LabelName).HasMaxLength(200);
        builder.Property(s => s.TaskTitle).HasMaxLength(500);
        builder.Property(s => s.ListButtonText).HasMaxLength(200);
        builder.Property(s => s.ListSectionsJson);
        builder.HasIndex(s => s.FlowId);
    }
}

public class AutomationFlowTriggerLogConfiguration : IEntityTypeConfiguration<AutomationFlowTriggerLog>
{
    public void Configure(EntityTypeBuilder<AutomationFlowTriggerLog> builder)
    {
        builder.ToTable("AutomationFlowTriggerLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.TriggerType).HasMaxLength(100).IsRequired();
        builder.HasIndex(l => new { l.FlowId, l.ConversationId, l.TriggeredAt });
        builder.HasIndex(l => l.TenantId);
    }
}

public class PendingAutomationStepConfiguration : IEntityTypeConfiguration<PendingAutomationStep>
{
    public void Configure(EntityTypeBuilder<PendingAutomationStep> builder)
    {
        builder.ToTable("PendingAutomationSteps");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.ExternalId).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Channel).HasMaxLength(50).IsRequired();
        builder.Property(p => p.ActionType).HasMaxLength(100).IsRequired();
        builder.Property(p => p.TemplateId).HasMaxLength(100);
        builder.Property(p => p.MessageBody).HasMaxLength(4000);
        builder.Property(p => p.AgentId).HasMaxLength(100);
        builder.Property(p => p.AgentName).HasMaxLength(200);
        builder.Property(p => p.LabelId).HasMaxLength(100);
        builder.Property(p => p.LabelName).HasMaxLength(200);
        builder.Property(p => p.StageId).HasMaxLength(100);
        builder.Property(p => p.TaskTitle).HasMaxLength(500);
        builder.HasIndex(p => new { p.ProcessedAt, p.DueAt, p.Cancelled });
        builder.HasIndex(p => p.ConversationId);
    }
}
