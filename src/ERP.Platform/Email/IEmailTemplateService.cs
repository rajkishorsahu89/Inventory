namespace ERP.Platform.Email;

public record EmailTemplateDto(string Code, string Label, string Subject, string Body, IReadOnlyList<string> Placeholders, bool IsCustomised);

public interface IEmailTemplateService
{
    // Merges EmailTemplateCatalog's fixed definitions with any tenant
    // override — always returns exactly EmailTemplateCatalog.Definitions.Count
    // rows; IsCustomised marks which ones have a saved override.
    Task<IReadOnlyList<EmailTemplateDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task Save(Guid tenantId, string code, string subject, string body, CancellationToken cancellationToken);

    Task ResetToDefault(Guid tenantId, string code, CancellationToken cancellationToken);

    // Resolves the tenant's override (or the catalog default) for `code` and
    // substitutes {{Placeholder}} tokens — including {{SenderName}}, filled in
    // here from the tenant's default EmailAccount so callers never resolve it
    // themselves.
    Task<(string Subject, string Body)> Render(
        Guid tenantId, string code, IReadOnlyDictionary<string, string> placeholders, CancellationToken cancellationToken);
}
