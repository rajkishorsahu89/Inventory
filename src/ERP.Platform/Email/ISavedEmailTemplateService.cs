namespace ERP.Platform.Email;

public record SavedEmailTemplateDto(Guid Id, string Name, string Subject, string Body, DateTimeOffset UpdatedAt);

public interface ISavedEmailTemplateService
{
    Task<IReadOnlyList<SavedEmailTemplateDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task<Guid> Create(Guid tenantId, string name, string subject, string body, CancellationToken cancellationToken);

    Task Update(Guid tenantId, Guid id, string name, string subject, string body, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken);
}
