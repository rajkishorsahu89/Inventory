namespace ERP.Modules.Crm.Application.EmailSequences;

public record EmailSequenceStepDto(Guid Id, int DayOffset, string Subject, string Body);

public record EmailSequenceDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<EmailSequenceStepDto> Steps);

public record CreateSequenceRequest(string Name, string? Description, IReadOnlyList<CreateStepRequest> Steps);
public record CreateStepRequest(int DayOffset, string Subject, string Body);
public record UpdateSequenceRequest(string Name, string? Description, bool IsActive);

public interface IEmailSequenceService
{
    Task<IReadOnlyList<EmailSequenceDto>> GetAll(CancellationToken ct);
    Task<EmailSequenceDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateSequenceRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateSequenceRequest request, CancellationToken ct);
    Task AddStep(Guid sequenceId, int dayOffset, string subject, string body, CancellationToken ct);
    Task RemoveStep(Guid sequenceId, Guid stepId, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
}
