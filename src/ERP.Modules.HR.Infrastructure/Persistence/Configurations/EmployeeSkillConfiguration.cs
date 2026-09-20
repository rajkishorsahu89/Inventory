using ERP.Modules.HR.Domain.Skills;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeSkillConfiguration : IEntityTypeConfiguration<EmployeeSkill>
{
    public void Configure(EntityTypeBuilder<EmployeeSkill> builder)
    {
        builder.ToTable("EmployeeSkills");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Proficiency).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(s => new { s.EmployeeId, s.SkillId }).IsUnique();
    }
}
