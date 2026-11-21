using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class CalibrationSessionConfiguration : IEntityTypeConfiguration<CalibrationSession>
{
    public void Configure(EntityTypeBuilder<CalibrationSession> builder)
    {
        builder.ToTable("CalibrationSessions", "hr");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasMany(s => s.Entries)
            .WithOne()
            .HasForeignKey(e => e.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CalibrationEntryConfiguration : IEntityTypeConfiguration<CalibrationEntry>
{
    public void Configure(EntityTypeBuilder<CalibrationEntry> builder)
    {
        builder.ToTable("CalibrationEntries", "hr");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Notes).HasMaxLength(1000);
        builder.Property(e => e.OriginalRating).HasColumnType("decimal(3,1)");
        builder.Property(e => e.CalibratedRating).HasColumnType("decimal(3,1)");
        builder.HasIndex(e => new { e.SessionId, e.EmployeeId }).IsUnique();
    }
}
