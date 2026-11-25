namespace ERP.Modules.Crm.Domain.SocialPages;

public interface ISocialPageRepository
{
    Task<IReadOnlyList<SocialPageConnection>> GetAllAsync(CancellationToken ct);
    Task<SocialPageConnection?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(SocialPageConnection connection, CancellationToken ct);
    void Remove(SocialPageConnection connection);
}
