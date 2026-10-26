using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.CustomFields.Infrastructure.Persistence;

public class CustomFieldDefinition : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string EntityType { get; set; } = null!;
    public string FieldName { get; set; } = null!;
    public string Label { get; set; } = null!;
    public string FieldType { get; set; } = null!;
    public string? Options { get; set; }
    public bool IsRequired { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class CustomFieldValue : Entity
{
    public new Guid Id { get => base.Id; set => base.Id = value; }
    public new Guid TenantId { get => base.TenantId; set => base.TenantId = value; }
    public string EntityType { get; set; } = null!;
    public Guid EntityId { get; set; }
    public Guid DefinitionId { get; set; }
    public string? Value { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CustomFieldsDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public CustomFieldsDbContext(DbContextOptions<CustomFieldsDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<CustomFieldDefinition> Definitions => Set<CustomFieldDefinition>();
    public DbSet<CustomFieldValue> Values => Set<CustomFieldValue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("customfields");

        modelBuilder.Entity<CustomFieldDefinition>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.EntityType).HasMaxLength(50).IsRequired();
            e.Property(d => d.FieldName).HasMaxLength(100).IsRequired();
            e.Property(d => d.Label).HasMaxLength(200).IsRequired();
            e.Property(d => d.FieldType).HasMaxLength(20).IsRequired();
            e.Property(d => d.Options).HasMaxLength(2000);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
            e.Ignore(d => d.DomainEvents);
        });

        modelBuilder.Entity<CustomFieldValue>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.EntityType).HasMaxLength(50).IsRequired();
            e.Property(v => v.Value).HasMaxLength(2000);
            e.HasIndex(v => new { v.EntityType, v.EntityId, v.DefinitionId }).IsUnique();
            e.HasQueryFilter(v => v.TenantId == _tenantContext.TenantId);
            e.Ignore(v => v.DomainEvents);
        });
    }
}
