namespace ERP.Modules.HR.Domain.ShiftSwap;

public interface IShiftSwapRequestRepository
{
    Task<ShiftSwapRequest?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ShiftSwapRequest>> GetForEmployeeAsync(Guid employeeId, CancellationToken ct);
    Task<IReadOnlyList<ShiftSwapRequest>> GetPendingManagerApprovalAsync(CancellationToken ct);
    void Add(ShiftSwapRequest request);
}
