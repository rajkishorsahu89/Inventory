using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

public class FinanceDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("finance");

        modelBuilder.Entity<Account>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.AccountCode).HasMaxLength(20).IsRequired();
            e.Property(a => a.Name).HasMaxLength(200).IsRequired();
            e.Property(a => a.Type).HasMaxLength(20).IsRequired();
            e.Property(a => a.Description).HasMaxLength(500);
            e.Property(a => a.Balance).HasColumnType("decimal(18,4)");
            e.HasIndex(a => new { a.TenantId, a.AccountCode }).IsUnique();
            e.HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.HasKey(j => j.Id);
            e.Property(j => j.EntryNumber).HasMaxLength(20).IsRequired();
            e.Property(j => j.Description).HasMaxLength(500).IsRequired();
            e.Property(j => j.Reference).HasMaxLength(100);
            e.Property(j => j.Status).HasMaxLength(10).IsRequired();
            e.Property(j => j.TotalDebit).HasColumnType("decimal(18,4)");
            e.Property(j => j.TotalCredit).HasColumnType("decimal(18,4)");
            e.HasMany(j => j.Lines).WithOne().HasForeignKey(l => l.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(j => new { j.TenantId, j.EntryNumber }).IsUnique();
            e.HasIndex(j => j.TenantId);
            e.HasQueryFilter(j => j.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<JournalEntryLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.AccountCode).HasMaxLength(20).IsRequired();
            e.Property(l => l.AccountName).HasMaxLength(200).IsRequired();
            e.Property(l => l.Description).HasMaxLength(500);
            e.Property(l => l.Debit).HasColumnType("decimal(18,4)");
            e.Property(l => l.Credit).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.JournalEntryId);
            e.HasIndex(l => l.TenantId);
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });
    }
}
