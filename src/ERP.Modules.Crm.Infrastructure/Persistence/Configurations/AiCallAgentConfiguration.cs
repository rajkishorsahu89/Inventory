using ERP.Modules.Crm.Domain.AiCalls;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class AiCallAgentConfiguration : IEntityTypeConfiguration<AiCallAgent>
{
    public void Configure(EntityTypeBuilder<AiCallAgent> builder)
    {
        builder.ToTable("AiCallAgents");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(1000);
        builder.Property(a => a.Status).HasMaxLength(50).IsRequired();
        builder.Property(a => a.Direction).HasMaxLength(50).IsRequired();
        builder.Property(a => a.Goal).HasMaxLength(100).IsRequired();
        builder.Property(a => a.AgentVoice).HasMaxLength(100).IsRequired();
        builder.Property(a => a.AgentPersonaName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Greeting).HasMaxLength(2000).IsRequired();
        builder.Property(a => a.CallWindowStart).HasMaxLength(10).IsRequired();
        builder.Property(a => a.CallWindowEnd).HasMaxLength(10).IsRequired();
        builder.HasIndex(a => a.TenantId);
    }
}

public class AiCallLogConfiguration : IEntityTypeConfiguration<AiCallLog>
{
    public void Configure(EntityTypeBuilder<AiCallLog> builder)
    {
        builder.ToTable("AiCallLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(l => l.ContactPhone).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Direction).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Status).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Outcome).HasMaxLength(100).IsRequired();
        builder.Property(l => l.TranscriptSummary).HasMaxLength(4000);
        builder.Property(l => l.RecordingUrl).HasMaxLength(500);
        builder.HasIndex(l => l.AgentId);
        builder.HasIndex(l => l.TenantId);
    }
}
