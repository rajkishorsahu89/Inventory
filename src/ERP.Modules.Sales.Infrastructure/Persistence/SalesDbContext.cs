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
    public DbSet<DeliveryLine> DeliveryLines => Set<DeliveryLine>();
    public DbSet<SalesCommission> SalesCommissions => Set<SalesCommission>();
    public DbSet<CreditNote> CreditNotes => Set<CreditNote>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<CustomerLoginToken> CustomerLoginTokens => Set<CustomerLoginToken>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceListLine> PriceListLines => Set<PriceListLine>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnLine> SalesReturnLines => Set<SalesReturnLine>();
    public DbSet<DunningNotice> DunningNotices => Set<DunningNotice>();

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
            e.Property(o => o.RejectionReason).HasMaxLength(500);
            e.Property(o => o.SalesPerson).HasMaxLength(200);
            e.Property(o => o.Currency).HasMaxLength(10).HasDefaultValue("INR").IsRequired();
            e.Property(o => o.ExchangeRate).HasColumnType("decimal(14,6)").HasDefaultValue(1m);
            e.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(o => o.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesOrderLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(l => l.TaxRatePercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
            e.Property(l => l.FulfilledQty).HasDefaultValue(0);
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
            e.Property(c => c.CreditLimit).HasColumnType("decimal(18,4)");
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
            e.Property(q => q.SalesPerson).HasMaxLength(200);
            e.HasMany(q => q.Lines).WithOne().HasForeignKey(l => l.QuotationId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(q => q.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesQuotationLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(l => l.TaxRatePercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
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
            e.HasMany(d => d.Lines).WithOne().HasForeignKey(l => l.DeliveryId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(d => d.SoId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<DeliveryLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.HasIndex(l => l.DeliveryId);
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

        modelBuilder.Entity<CreditNote>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.CreditNoteNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.InvoiceNumber).HasMaxLength(100).IsRequired();
            e.Property(c => c.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(c => c.Amount).HasColumnType("decimal(18,4)");
            e.Property(c => c.Reason).HasMaxLength(1000).IsRequired();
            e.Property(c => c.Status).HasMaxLength(30).IsRequired();
            e.HasIndex(c => c.InvoiceId);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SupportTicket>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.TicketNumber).HasMaxLength(50).IsRequired();
            e.Property(t => t.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(t => t.Subject).HasMaxLength(500).IsRequired();
            e.Property(t => t.Description).HasMaxLength(4000).IsRequired();
            e.Property(t => t.Status).HasMaxLength(30).IsRequired();
            e.Property(t => t.Priority).HasMaxLength(20).IsRequired();
            e.Property(t => t.AssignedTo).HasMaxLength(200);
            e.Property(t => t.SlaBreached).HasDefaultValue(false);
            e.Property(t => t.EscalationLevel).HasDefaultValue(0);
            e.HasIndex(t => t.TenantId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesReturn>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.ReturnNumber).HasMaxLength(50).IsRequired();
            e.Property(r => r.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(r => r.SoNumber).HasMaxLength(50);
            e.Property(r => r.Reason).HasMaxLength(1000).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(1000);
            e.Property(r => r.Status).HasMaxLength(30).IsRequired();
            e.HasMany(r => r.Lines).WithOne().HasForeignKey(l => l.SalesReturnId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SalesReturnLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.SalesReturnId);
        });

        modelBuilder.Entity<DunningNotice>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.NoticeNumber).HasMaxLength(50).IsRequired();
            e.Property(d => d.InvoiceNumber).HasMaxLength(100).IsRequired();
            e.Property(d => d.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(d => d.OutstandingAmount).HasColumnType("decimal(18,4)");
            e.Property(d => d.Status).HasMaxLength(30).IsRequired();
            e.Property(d => d.Notes).HasMaxLength(1000);
            e.HasIndex(d => d.InvoiceId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<TicketComment>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Author).HasMaxLength(200).IsRequired();
            e.Property(c => c.Content).HasMaxLength(4000).IsRequired();
            e.HasIndex(c => c.TicketId);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<CustomerLoginToken>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.TokenHash).HasMaxLength(100).IsRequired();
            e.HasIndex(t => t.TokenHash);
        });

        modelBuilder.Entity<PriceList>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Description).HasMaxLength(1000);
            e.HasMany(p => p.Lines).WithOne().HasForeignKey(l => l.PriceListId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PriceListLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.PriceListId);
        });
    }
}
