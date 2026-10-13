using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.Infrastructure.Persistence;

public class SalesDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public SalesDbContext(DbContextOptions<SalesDbContext> options, ITenantContext tenantContext) : base(options)
        => _tenantContext = tenantContext;

    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerInvoice> CustomerInvoices => Set<CustomerInvoice>();
    public DbSet<SalesQuotation> SalesQuotations => Set<SalesQuotation>();
    public DbSet<SalesQuotationLine> SalesQuotationLines => Set<SalesQuotationLine>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<SalesCommission> SalesCommissions => Set<SalesCommission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("sales");

        modelBuilder.Entity<SalesOrder>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.SoNumber).HasMaxLength(50).IsRequired();
            e.Property(o => o.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(o => o.CustomerEmail).HasMaxLength(200);
            e.Property(o => o.CustomerPhone).HasMaxLength(50);
            e.Property(o => o.Status).HasMaxLength(30).IsRequired();
            e.Property(o => o.Notes).HasMaxLength(1000);
            e.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(o => o.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesOrderLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.SalesOrderId);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(200).IsRequired();
            e.Property(c => c.Email).HasMaxLength(200);
            e.Property(c => c.Phone).HasMaxLength(50);
            e.Property(c => c.ContactPerson).HasMaxLength(200);
            e.Property(c => c.Address).HasMaxLength(500);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<CustomerInvoice>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.InvoiceNumber).HasMaxLength(100).IsRequired();
            e.Property(i => i.SoNumber).HasMaxLength(50).IsRequired();
            e.Property(i => i.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(i => i.CustomerEmail).HasMaxLength(200);
            e.Property(i => i.Status).HasMaxLength(30).IsRequired();
            e.Property(i => i.Notes).HasMaxLength(1000);
            e.Property(i => i.TotalAmount).HasColumnType("decimal(18,4)");
            e.Property(i => i.AmountPaid).HasColumnType("decimal(18,4)");
            e.HasIndex(i => i.SoId);
            e.HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesQuotation>(e =>
        {
            e.HasKey(q => q.Id);
            e.Property(q => q.QuoteNumber).HasMaxLength(50).IsRequired();
            e.Property(q => q.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(q => q.CustomerEmail).HasMaxLength(200);
            e.Property(q => q.CustomerPhone).HasMaxLength(50);
            e.Property(q => q.Status).HasMaxLength(30).IsRequired();
            e.Property(q => q.Notes).HasMaxLength(1000);
            e.HasMany(q => q.Lines).WithOne().HasForeignKey(l => l.QuotationId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(q => q.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesQuotationLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.QuotationId);
        });

        modelBuilder.Entity<Delivery>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DeliveryNumber).HasMaxLength(50).IsRequired();
            e.Property(d => d.SoNumber).HasMaxLength(50).IsRequired();
            e.Property(d => d.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(d => d.DeliveryAddress).HasMaxLength(500);
            e.Property(d => d.Status).HasMaxLength(30).IsRequired();
            e.Property(d => d.TrackingNumber).HasMaxLength(100);
            e.Property(d => d.Notes).HasMaxLength(1000);
            e.HasIndex(d => d.SoId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesCommission>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.SalesPerson).HasMaxLength(200).IsRequired();
            e.Property(c => c.TotalSales).HasColumnType("decimal(18,4)");
            e.Property(c => c.CommissionRate).HasColumnType("decimal(5,2)");
            e.Property(c => c.CommissionAmount).HasColumnType("decimal(18,4)");
            e.Property(c => c.Status).HasMaxLength(30).IsRequired();
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });
    }
}
