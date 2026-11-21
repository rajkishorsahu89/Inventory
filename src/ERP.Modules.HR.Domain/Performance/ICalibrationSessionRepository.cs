namespace ERP.Modules.HR.Domain.Performance;

public interface ICalibrationSessionRepository
{
    Task<CalibrationSession?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CalibrationSession>> GetAllAsync(CancellationToken ct);
    void Add(CalibrationSession session);
}
