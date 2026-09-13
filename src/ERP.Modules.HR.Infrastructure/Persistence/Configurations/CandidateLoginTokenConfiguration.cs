using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class CandidateLoginTokenConfiguration : IEntityTypeConfiguration<CandidateLoginToken>
{
    public void Configure(EntityTypeBuilder<CandidateLoginToken> builder)
    {
        builder.ToTable("CandidateLoginToken");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).HasMaxLength(255).IsRequired();

        builder.HasIndex(t => t.TokenHash);
        builder.HasIndex(t => t.CandidateId);
    }
}
