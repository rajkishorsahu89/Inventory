using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
                v => (IReadOnlyList<AssignmentRuleAgent>)(JsonSerializer.Deserialize<List<AssignmentRuleAgent>>(v, (JsonSerializerOptions?)null) ?? new())
            )
            .Metadata.SetValueComparer(new ValueComparer<IReadOnlyList<AssignmentRuleAgent>>(
                (a, b) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(b, (JsonSerializerOptions?)null),
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null).GetHashCode(),
                v => (IReadOnlyList<AssignmentRuleAgent>)(JsonSerializer.Deserialize<List<AssignmentRuleAgent>>(JsonSerializer.Serialize(v, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null) ?? new())
            ));
    }
}
