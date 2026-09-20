namespace ERP.Platform.Email;

public record EmailAccountDto(Guid Id, string Name, string FromDisplayName, bool IsDefaultOutgoing, DateTimeOffset CreatedAt);

public interface IEmailAccountService
{
    Task<IReadOnlyList<EmailAccountDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task<Guid> Create(Guid tenantId, string name, string fromDisplayName, CancellationToken cancellationToken);

    Task SetDefault(Guid tenantId, Guid id, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken);
}
