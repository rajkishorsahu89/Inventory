namespace ERP.Modules.HR.Application.Shifts;

public interface IShiftReadService
{
    Task<IReadOnlyList<ShiftDto>> GetAll(CancellationToken cancellationToken);
}
