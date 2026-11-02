namespace ERP.Modules.Payroll.Domain.Bonuses;

public interface IBonusRepository
{
    Task<Bonus?> GetById(Guid id, CancellationToken cancellationToken);

    // Batched for the payroll run loop — one query for every employee being
    // processed, not one query per employee (see RunPayrollCommandHandler).
    Task<IReadOnlyList<Bonus>> GetUnpaidByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);

    // Used to compensate a reversed or discarded run.
    Task<IReadOnlyList<Bonus>> GetByPayrollRunId(Guid payrollRunId, CancellationToken cancellationToken);

    Task Add(Bonus bonus, CancellationToken cancellationToken);
    Task Remove(Bonus bonus, CancellationToken cancellationToken);
}
