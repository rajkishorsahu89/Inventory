using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class ReimbursementReceiptRepository : IReimbursementReceiptRepository
{
    private readonly PayrollDbContext _db;

    public ReimbursementReceiptRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task Add(ReimbursementReceipt receipt, CancellationToken cancellationToken)
    {
        _db.ReimbursementReceipts.Add(receipt);
        return Task.CompletedTask;
    }

    public Task<ReimbursementReceipt?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.ReimbursementReceipts.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ReimbursementReceipt>> GetByClaimId(Guid claimId, CancellationToken cancellationToken)
        => await _db.ReimbursementReceipts
            .Where(r => r.ClaimId == claimId)
            .OrderBy(r => r.UploadedAt)
            .ToListAsync(cancellationToken);

    public Task Remove(ReimbursementReceipt receipt, CancellationToken cancellationToken)
    {
        _db.ReimbursementReceipts.Remove(receipt);
        return Task.CompletedTask;
    }
}
