namespace ERP.Modules.Crm.Domain.CannedResponses;

public interface ICannedResponseRepository
{
    Task<IReadOnlyList<CannedResponse>> GetAllAsync(CancellationToken ct);
    Task<CannedResponse?> GetByIdAsync(Guid id, CancellationToken ct);
    void Add(CannedResponse response);
    void Remove(CannedResponse response);
}
