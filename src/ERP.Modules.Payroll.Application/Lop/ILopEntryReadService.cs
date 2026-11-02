namespace ERP.Modules.Payroll.Application.Lop;

public interface ILopEntryReadService
{
    Task<IReadOnlyList<LopEntryDto>> GetAll(int? month, int? year, CancellationToken cancellationToken);
}
