namespace ERP.Platform.Email;

public record EmailAccountDto(
    Guid Id, string Name, string FromDisplayName, bool IsDefaultOutgoing,
    string? Service, string? Domain, bool EnableIncoming, bool EnableOutgoing, DateTimeOffset CreatedAt);

public interface IEmailAccountService
{
    Task<IReadOnlyList<EmailAccountDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task<Guid> Create(
        Guid tenantId, string name, string fromDisplayName, string? service, string? domain,
        bool enableIncoming, bool enableOutgoing, CancellationToken cancellationToken);

    Task Update(
        Guid tenantId, Guid id, string name, string fromDisplayName, string? service, string? domain,
        bool enableIncoming, bool enableOutgoing, CancellationToken cancellationToken);

    Task SetDefault(Guid tenantId, Guid id, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken);
}
