using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> builder)
    {
        builder.ToTable("Offer");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.OfferedCtc).HasColumnType("decimal(18,2)");
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Notes).HasMaxLength(2000);
        builder.Property(o => o.DeclineReason).HasMaxLength(1000);
        builder.Property(o => o.OfferLetterStorageKey).HasMaxLength(500);
        builder.Property(o => o.OfferLetterFileName).HasMaxLength(500);
        builder.Property(o => o.BasicMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.HraMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.SpecialAllowanceMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.LtaMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.MobileMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.PetrolMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.DriverMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.ProfessionalImprovementMonthly).HasColumnType("decimal(18,2)");
        builder.Property(o => o.InternetMonthly).HasColumnType("decimal(18,2)");

        builder.HasIndex(o => o.JobApplicationId).IsUnique();
    }
}
