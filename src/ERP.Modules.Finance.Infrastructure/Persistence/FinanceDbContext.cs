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
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BudgetLine> BudgetLines => Set<BudgetLine>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
    public DbSet<ExpenseClaim> ExpenseClaims => Set<ExpenseClaim>();
    public DbSet<ExpenseClaimLine> ExpenseClaimLines => Set<ExpenseClaimLine>();
    public DbSet<GstReturn> GstReturns => Set<GstReturn>();
    public DbSet<RecurringJournalTemplate> RecurringJournalTemplates => Set<RecurringJournalTemplate>();
    public DbSet<RecurringJournalLine> RecurringJournalLines => Set<RecurringJournalLine>();
    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();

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
            e.Property(j => j.Status).HasMaxLength(20).IsRequired();
            e.Property(j => j.ApprovalStatus).HasMaxLength(20).IsRequired().HasDefaultValue("None");
            e.Property(j => j.ApprovalRejectionReason).HasMaxLength(500);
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

        modelBuilder.Entity<Budget>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Name).HasMaxLength(200).IsRequired();
            e.HasMany(b => b.Lines).WithOne().HasForeignKey(l => l.BudgetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(b => b.TenantId);
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<BudgetLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.AccountCode).HasMaxLength(20).IsRequired();
            e.Property(l => l.AccountName).HasMaxLength(200).IsRequired();
            e.Property(l => l.AccountType).HasMaxLength(20).IsRequired();
            e.Property(l => l.Amount).HasColumnType("decimal(18,4)");
            e.HasIndex(l => new { l.TenantId, l.BudgetId, l.AccountId, l.Month }).IsUnique();
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<BankAccount>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.AccountName).HasMaxLength(200).IsRequired();
            e.Property(b => b.AccountNumber).HasMaxLength(50).IsRequired();
            e.Property(b => b.BankName).HasMaxLength(200).IsRequired();
            e.Property(b => b.OpeningBalance).HasColumnType("decimal(18,4)");
            e.HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<BankStatementLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Description).HasMaxLength(500).IsRequired();
            e.Property(l => l.Amount).HasColumnType("decimal(18,4)");
            e.Property(l => l.Reference).HasMaxLength(100);
            e.HasIndex(l => l.BankAccountId);
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ExpenseClaim>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.ClaimNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.EmployeeName).HasMaxLength(200).IsRequired();
            e.Property(c => c.Department).HasMaxLength(200).IsRequired();
            e.Property(c => c.TotalAmount).HasColumnType("decimal(18,4)");
            e.Property(c => c.Status).HasMaxLength(30).IsRequired();
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.Property(c => c.RejectionReason).HasMaxLength(500);
            e.Property(c => c.AttachmentFileName).HasMaxLength(500);
            e.Property(c => c.AttachmentStorageKey).HasMaxLength(1000);
            e.Property(c => c.AttachmentContentType).HasMaxLength(100);
            e.HasMany(c => c.Lines).WithOne().HasForeignKey(l => l.ExpenseClaimId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<FinancialPeriod>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.ClosedBy).HasMaxLength(200);
            e.HasIndex(p => new { p.TenantId, p.Year, p.Month }).IsUnique();
            e.HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ExpenseClaimLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Category).HasMaxLength(50).IsRequired();
            e.Property(l => l.Description).HasMaxLength(500).IsRequired();
            e.Property(l => l.Amount).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.ExpenseClaimId);
        });

        modelBuilder.Entity<RecurringJournalTemplate>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.Description).HasMaxLength(500);
            e.Property(t => t.Frequency).HasMaxLength(10).IsRequired();
            e.HasMany(t => t.Lines).WithOne().HasForeignKey(l => l.TemplateId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(t => t.TenantId);
            e.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<RecurringJournalLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.AccountCode).HasMaxLength(20).IsRequired();
            e.Property(l => l.AccountName).HasMaxLength(200).IsRequired();
            e.Property(l => l.Description).HasMaxLength(500);
            e.Property(l => l.Debit).HasColumnType("decimal(18,4)");
            e.Property(l => l.Credit).HasColumnType("decimal(18,4)");
            e.HasIndex(l => l.TemplateId);
            e.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<GstReturn>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.ReturnNumber).HasMaxLength(20).IsRequired();
            e.Property(r => r.OutputTax).HasColumnType("decimal(18,4)");
            e.Property(r => r.InputTax).HasColumnType("decimal(18,4)");
            e.Property(r => r.NetTax).HasColumnType("decimal(18,4)");
            e.Property(r => r.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(r => r.TenantId);
            e.HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        });
    }
}

