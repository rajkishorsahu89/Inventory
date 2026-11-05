using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class CandidateDocumentRequestConfiguration : IEntityTypeConfiguration<CandidateDocumentRequest>
{
    public void Configure(EntityTypeBuilder<CandidateDocumentRequest> builder)
    {
        builder.ToTable("CandidateDocumentRequest");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Title).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property(r => r.StorageKey).HasMaxLength(500);
        builder.Property(r => r.OriginalFileName).HasMaxLength(300);
        builder.HasIndex(r => r.CandidateId);
    }
}
