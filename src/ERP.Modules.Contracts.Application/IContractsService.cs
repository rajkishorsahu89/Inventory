namespace ERP.Modules.Contracts.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record ContractLineDto(Guid Id, string Description, decimal Qty, decimal UnitPrice, decimal Amount);

public record ContractDto(
    Guid Id, string ContractNumber, string Title,
    string PartyType, Guid? PartyId, string PartyName,
    string ContractType, DateTime StartDate, DateTime? EndDate,
    decimal Value, string Status, int RenewalAlertDays,
    string? Notes, DateTime CreatedAt,
    IReadOnlyList<ContractLineDto> Lines);

public record ContractSummaryDto(
    Guid Id, string ContractNumber, string Title,
    string PartyType, string PartyName, string ContractType,
    DateTime StartDate, DateTime? EndDate,
    decimal Value, string Status, DateTime CreatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record ContractLineRequest(string Description, decimal Qty, decimal UnitPrice);

public record CreateContractRequest(
    string Title, string PartyType, Guid? PartyId, string PartyName,
    string ContractType, DateTime StartDate, DateTime? EndDate,
    decimal Value, int RenewalAlertDays, string? Notes,
    List<ContractLineRequest> Lines);

public record UpdateContractRequest(
    string Title, string PartyType, Guid? PartyId, string PartyName,
    string ContractType, DateTime StartDate, DateTime? EndDate,
    decimal Value, int RenewalAlertDays, string? Notes,
    List<ContractLineRequest> Lines);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IContractsService
{
    Task<IReadOnlyList<ContractSummaryDto>> GetAll(CancellationToken ct);
    Task<ContractDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateContractRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateContractRequest request, CancellationToken ct);
    Task Sign(Guid id, CancellationToken ct);
    Task Terminate(Guid id, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ContractSummaryDto>> GetDueForRenewal(int withinDays, CancellationToken ct);
}
