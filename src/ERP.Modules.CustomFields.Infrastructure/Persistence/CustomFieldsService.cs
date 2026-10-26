using ERP.Modules.CustomFields.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.CustomFields.Infrastructure.Persistence;

public class CustomFieldsService : ICustomFieldsService
{
    private readonly CustomFieldsDbContext _db;

    public CustomFieldsService(CustomFieldsDbContext db) => _db = db;

    public async Task<IReadOnlyList<CustomFieldDefinitionDto>> GetDefinitions(string? entityType, CancellationToken ct)
    {
        var q = _db.Definitions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(entityType))
            q = q.Where(d => d.EntityType == entityType);
        var rows = await q.OrderBy(d => d.EntityType).ThenBy(d => d.DisplayOrder).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> CreateDefinition(Guid tenantId, CreateDefinitionRequest request, CancellationToken ct)
    {
        var def = new CustomFieldDefinition
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EntityType = request.EntityType,
            FieldName = request.FieldName,
            Label = request.Label,
            FieldType = request.FieldType,
            Options = request.Options,
            IsRequired = request.IsRequired,
            DisplayOrder = request.DisplayOrder,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Definitions.Add(def);
        await _db.SaveChangesAsync(ct);
        return def.Id;
    }

    public async Task UpdateDefinition(Guid id, UpdateDefinitionRequest request, CancellationToken ct)
    {
        var def = await _db.Definitions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Definition not found.");
        def.Label = request.Label;
        def.FieldType = request.FieldType;
        def.Options = request.Options;
        def.IsRequired = request.IsRequired;
        def.DisplayOrder = request.DisplayOrder;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleDefinition(Guid id, CancellationToken ct)
    {
        var def = await _db.Definitions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Definition not found.");
        def.IsActive = !def.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteDefinition(Guid id, CancellationToken ct)
    {
        var def = await _db.Definitions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Definition not found.");
        _db.Definitions.Remove(def);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CustomFieldValueDto>> GetValues(string entityType, Guid entityId, CancellationToken ct)
    {
        var defs = await _db.Definitions.AsNoTracking()
            .Where(d => d.EntityType == entityType && d.IsActive)
            .ToListAsync(ct);
        var values = await _db.Values.AsNoTracking()
            .Where(v => v.EntityType == entityType && v.EntityId == entityId)
            .ToListAsync(ct);

        return defs.Select(d =>
        {
            var v = values.FirstOrDefault(x => x.DefinitionId == d.Id);
            return new CustomFieldValueDto(
                v?.Id ?? Guid.Empty, entityId, d.Id,
                d.FieldName, d.Label, d.FieldType,
                v?.Value,
                v?.CreatedAt ?? DateTime.MinValue,
                v?.UpdatedAt ?? DateTime.MinValue);
        }).ToList();
    }

    public async Task UpsertValue(Guid tenantId, string entityType, Guid entityId, UpsertValueRequest request, CancellationToken ct)
    {
        var existing = await _db.Values.SingleOrDefaultAsync(
            v => v.EntityType == entityType && v.EntityId == entityId && v.DefinitionId == request.DefinitionId, ct);

        if (existing is null)
        {
            _db.Values.Add(new CustomFieldValue
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                EntityType = entityType,
                EntityId = entityId,
                DefinitionId = request.DefinitionId,
                Value = request.Value,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
        }
        else
        {
            existing.Value = request.Value;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
    }

    private static CustomFieldDefinitionDto ToDto(CustomFieldDefinition d) => new(
        d.Id, d.EntityType, d.FieldName, d.Label, d.FieldType,
        d.Options, d.IsRequired, d.DisplayOrder, d.IsActive, d.CreatedAt);
}
