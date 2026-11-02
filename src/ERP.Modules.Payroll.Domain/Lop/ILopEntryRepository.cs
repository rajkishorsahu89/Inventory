namespace ERP.Modules.Payroll.Domain.Lop;

public interface ILopEntryRepository
{
    Task<LopEntry?> GetById(Guid id, CancellationToken cancellationToken);

    // Used by the payroll run engine to pull LOP data for a given period.
    Task<IReadOnlyList<LopEntry>> GetByPeriod(int month, int year, CancellationToken cancellationToken);

    Task Add(LopEntry entry, CancellationToken cancellationToken);
    Task Remove(LopEntry entry, CancellationToken cancellationToken);
}
