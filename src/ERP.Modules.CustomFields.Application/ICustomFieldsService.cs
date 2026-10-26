namespace ERP.Modules.CustomFields.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record CustomFieldDefinitionDto(
    Guid Id, string EntityType, string FieldName, string Label,
    string FieldType, string? Options, bool IsRequired,
    int DisplayOrder, bool IsActive, DateTime CreatedAt);

public record CustomFieldValueDto(
    Guid Id, Guid EntityId, Guid DefinitionId, string FieldName,
    string Label, string FieldType, string? Value,
    DateTime CreatedAt, DateTime UpdatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateDefinitionRequest(
    string EntityType, string FieldName, string Label,
    string FieldType, string? Options, bool IsRequired, int DisplayOrder);

public record UpdateDefinitionRequest(
    string Label, string FieldType, string? Options,
    bool IsRequired, int DisplayOrder);

public record UpsertValueRequest(Guid DefinitionId, string? Value);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface ICustomFieldsService
{
    Task<IReadOnlyList<CustomFieldDefinitionDto>> GetDefinitions(string? entityType, CancellationToken ct);
    Task<Guid> CreateDefinition(Guid tenantId, CreateDefinitionRequest request, CancellationToken ct);
    Task UpdateDefinition(Guid id, UpdateDefinitionRequest request, CancellationToken ct);
    Task ToggleDefinition(Guid id, CancellationToken ct);
    Task DeleteDefinition(Guid id, CancellationToken ct);

    Task<IReadOnlyList<CustomFieldValueDto>> GetValues(string entityType, Guid entityId, CancellationToken ct);
    Task UpsertValue(Guid tenantId, string entityType, Guid entityId, UpsertValueRequest request, CancellationToken ct);
}
