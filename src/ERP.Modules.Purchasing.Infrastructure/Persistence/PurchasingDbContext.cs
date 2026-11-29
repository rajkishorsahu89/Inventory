using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchasing.Infrastructure.Persistence;

public class PurchasingDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public PurchasingDbContext(DbContextOptions<PurchasingDbContext> options, ITenantContext tenantContext) : base(options)
        => _tenantContext = tenantContext;

    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<SupplierInvoice> SupplierInvoices => Set<SupplierInvoice>();
    public DbSet<PurchaseRfq> PurchaseRfqs => Set<PurchaseRfq>();
    public DbSet<PurchaseRfqLine> PurchaseRfqLines => Set<PurchaseRfqLine>();
    public DbSet<GoodsReceiptNote> GoodsReceiptNotes => Set<GoodsReceiptNote>();
    public DbSet<GrnLine> GrnLines => Set<GrnLine>();
    public DbSet<DebitNote> DebitNotes => Set<DebitNote>();
    public DbSet<PurchaseRequisition> PurchaseRequisitions => Set<PurchaseRequisition>();
    public DbSet<PurchaseRequisitionLine> PurchaseRequisitionLines => Set<PurchaseRequisitionLine>();
    public DbSet<SupplierLoginToken> SupplierLoginTokens => Set<SupplierLoginToken>();
    public DbSet<LandedCost> LandedCosts => Set<LandedCost>();
    public DbSet<SupplierRating> SupplierRatings => Set<SupplierRating>();
    public DbSet<SupplierPaymentSchedule> SupplierPaymentSchedules => Set<SupplierPaymentSchedule>();
    public DbSet<PurchaseBudget> PurchaseBudgets => Set<PurchaseBudget>();
    public DbSet<SupplierDocument> SupplierDocuments => Set<SupplierDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("purchasing");

        modelBuilder.Entity<Supplier>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Name).HasMaxLength(200).IsRequired();
            e.Property(s => s.Email).HasMaxLength(200);
            e.Property(s => s.Phone).HasMaxLength(50);
            e.Property(s => s.ContactPerson).HasMaxLength(200);
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.PoNumber).HasMaxLength(50).IsRequired();
            e.Property(p => p.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(p => p.Status).HasMaxLength(30).IsRequired();
            e.Property(p => p.Notes).HasMaxLength(1000);
            e.Property(p => p.Currency).HasMaxLength(10).HasDefaultValue("INR").IsRequired();
            e.Property(p => p.ExchangeRate).HasColumnType("decimal(14,6)").HasDefaultValue(1m);
            e.HasMany(p => p.Lines).WithOne().HasForeignKey(l => l.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseOrderLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.Property(l => l.TaxRatePercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
            e.HasIndex(l => l.PurchaseOrderId);
        });

        modelBuilder.Entity<SupplierInvoice>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.InvoiceNumber).HasMaxLength(100).IsRequired();
            e.Property(i => i.PoNumber).HasMaxLength(50).IsRequired();
            e.Property(i => i.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(i => i.Status).HasMaxLength(30).IsRequired();
            e.Property(i => i.Notes).HasMaxLength(1000);
            e.Property(i => i.PaymentTerms).HasMaxLength(50);
            e.Property(i => i.TotalAmount).HasColumnType("decimal(18,4)");
            e.Property(i => i.AmountPaid).HasColumnType("decimal(18,4)");
            e.HasIndex(i => i.PoId);
            e.HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseRfq>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.RfqNumber).HasMaxLength(50).IsRequired();
            e.Property(r => r.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(r => r.Status).HasMaxLength(30).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(1000);
            e.HasMany(r => r.Lines).WithOne().HasForeignKey(l => l.RfqId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseRfqLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.RfqId);
        });

        modelBuilder.Entity<GoodsReceiptNote>(e =>
        {
            e.HasKey(g => g.Id);
            e.Property(g => g.GrnNumber).HasMaxLength(50).IsRequired();
            e.Property(g => g.PoNumber).HasMaxLength(50).IsRequired();
            e.Property(g => g.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(g => g.Status).HasMaxLength(30).IsRequired();
            e.Property(g => g.Notes).HasMaxLength(1000);
            e.HasMany(g => g.Lines).WithOne().HasForeignKey(l => l.GrnId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(g => g.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<GrnLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.GrnId);
        });

        modelBuilder.Entity<DebitNote>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DebitNoteNumber).HasMaxLength(50).IsRequired();
            e.Property(d => d.InvoiceNumber).HasMaxLength(100);
            e.Property(d => d.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(d => d.Amount).HasColumnType("decimal(18,4)");
            e.Property(d => d.Reason).HasMaxLength(1000).IsRequired();
            e.Property(d => d.Status).HasMaxLength(30).IsRequired();
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseRequisition>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.ReqNumber).HasMaxLength(50).IsRequired();
            e.Property(r => r.RequestedBy).HasMaxLength(200).IsRequired();
            e.Property(r => r.Department).HasMaxLength(200).IsRequired();
            e.Property(r => r.Status).HasMaxLength(30).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(1000);
            e.Property(r => r.RejectionReason).HasMaxLength(500);
            e.HasMany(r => r.Lines).WithOne().HasForeignKey(l => l.RequisitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseRequisitionLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
            e.Property(l => l.EstimatedUnitPrice).HasColumnType("decimal(18,4)");
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasIndex(l => l.RequisitionId);
        });

        modelBuilder.Entity<SupplierLoginToken>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.TokenHash).HasMaxLength(100).IsRequired();
            e.HasIndex(t => t.TokenHash);
        });

        modelBuilder.Entity<LandedCost>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.PoNumber).HasMaxLength(50).IsRequired();
            e.Property(l => l.CostType).HasMaxLength(50).IsRequired();
            e.Property(l => l.Amount).HasColumnType("decimal(18,4)");
            e.Property(l => l.AllocationMethod).HasMaxLength(20).IsRequired();
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasIndex(l => l.PoId);
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Supplier>(e =>
        {
            e.Property(s => s.AverageRating).HasColumnType("float");
        });

        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.Property(o => o.AcknowledgementNote).HasMaxLength(500);
        });

        modelBuilder.Entity<SupplierRating>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(r => r.GrnNumber).HasMaxLength(50).IsRequired();
            e.Property(r => r.Comment).HasMaxLength(1000);
            e.HasIndex(r => r.SupplierId);
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SupplierPaymentSchedule>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.InvoiceNumber).HasMaxLength(100).IsRequired();
            e.Property(s => s.SupplierName).HasMaxLength(200).IsRequired();
            e.Property(s => s.Amount).HasColumnType("decimal(18,4)");
            e.Property(s => s.Status).HasMaxLength(30).IsRequired();
            e.Property(s => s.Notes).HasMaxLength(500);
            e.HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseBudget>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.BudgetAmount).HasColumnType("decimal(18,4)");
            e.Property(b => b.Notes).HasMaxLength(500);
            e.HasIndex(b => new { b.TenantId, b.Year, b.Month }).IsUnique();
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PurchaseRfq>(e =>
        {
            e.Property(r => r.ResponseNotes).HasMaxLength(1000);
        });

        modelBuilder.Entity<SupplierDocument>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DocumentType).HasMaxLength(50).IsRequired();
            e.Property(d => d.FileName).HasMaxLength(500).IsRequired();
            e.Property(d => d.StorageKey).HasMaxLength(1000).IsRequired();
            e.Property(d => d.Description).HasMaxLength(500);
            e.HasIndex(d => d.SupplierId);
            e.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });
    }
}
