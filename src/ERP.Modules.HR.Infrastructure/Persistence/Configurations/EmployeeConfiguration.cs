using ERP.Modules.HR.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EmployeeCode).HasMaxLength(20).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(256).IsRequired();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(e => e.Gender).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.MaritalStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.BloodGroup).HasMaxLength(10);
        builder.Property(e => e.PersonalPhone).HasMaxLength(30);
        builder.Property(e => e.PersonalEmail).HasMaxLength(256);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.EmergencyContactName).HasMaxLength(200);
        builder.Property(e => e.EmergencyContactRelationship).HasMaxLength(100);
        builder.Property(e => e.EmergencyContactPhone).HasMaxLength(30);
        builder.Property(e => e.NationalId).HasMaxLength(100);
        builder.Property(e => e.Pan).HasMaxLength(10);
        builder.Property(e => e.AadharNumber).HasMaxLength(20);
        builder.Property(e => e.PassportNumber).HasMaxLength(20);
        builder.Property(e => e.DrivingLicenseNumber).HasMaxLength(20);
        builder.Property(e => e.State).HasMaxLength(100);
        builder.Property(e => e.BankAccountNumber).HasMaxLength(30);
        builder.Property(e => e.BankIfscCode).HasMaxLength(11);
        builder.Property(e => e.BankAccountHolderName).HasMaxLength(200);
        builder.Property(e => e.PhotoKey).HasMaxLength(500);

        builder.HasIndex(e => new { e.TenantId, e.Email }).IsUnique();
        builder.HasIndex(e => new { e.TenantId, e.EmployeeCode }).IsUnique();

        // One user account maps to at most one employee record per tenant; filtered
        // so multiple employees can still have a null (unlinked) UserId.
        builder.HasIndex(e => new { e.TenantId, e.UserId })
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");
    }
}
