using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class AssignmentRuleConfiguration : IEntityTypeConfiguration<AssignmentRule>
{
    public void Configure(EntityTypeBuilder<AssignmentRule> builder)
    {
        builder.ToTable("AssignmentRules", "crm");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Channel).HasMaxLength(20);
        builder.Property(r => r.Strategy).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.DirectAgentName).HasMaxLength(200);
        builder.HasIndex(r => r.TenantId);

        builder.Property(r => r.AgentPool)
            .HasColumnName("AgentPool")
            .HasColumnType("nvarchar(max)")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<AssignmentRuleAgent>>(v, (JsonSerializerOptions?)null) ?? new()
            );
    }
}
