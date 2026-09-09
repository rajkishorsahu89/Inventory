using ERP.Platform.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class OrganisationSubscriptionConfiguration : IEntityTypeConfiguration<OrganisationSubscription>
{
    public void Configure(EntityTypeBuilder<OrganisationSubscription> builder)
    {
        builder.ToTable("OrganisationSubscriptions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.PlanCode).HasMaxLength(50).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(s => s.OrganisationId).IsUnique();
        builder.HasIndex(s => new { s.Status, s.TrialEndsAt }); // TrialExpiryWorker's query shape
    }
}
