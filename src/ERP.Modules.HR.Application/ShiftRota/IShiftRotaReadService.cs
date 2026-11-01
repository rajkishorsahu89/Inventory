namespace ERP.Modules.HR.Application.ShiftRota;

public interface IShiftRotaReadService
{
    Task<IReadOnlyList<ShiftRotaEntryDto>> GetByDateRange(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}
