namespace ERP.Modules.Contracts.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record ContractLineDto(Guid Id, string Description, decimal Qty, decimal UnitPrice, decimal Amount);

public record ContractDto(
    Guid Id, string ContractNumber, string Title,
    string PartyType, Guid? PartyId, string PartyName,
    string ContractType, DateTime StartDate, DateTime? EndDate,
    decimal Value, string Status, int RenewalAlertDays,
    string? Notes, DateTime CreatedAt,
    IReadOnlyList<ContractLineDto> Lines,
    string? SignatureType, string? SignatureName, string? SignatureData, DateTime? SignedAt,
    string? PartySignatureType, string? PartySignatureName, string? PartySignatureData, DateTime? PartySignedAt,
    bool HasCustomPdf);

public record ContractSummaryDto(
    Guid Id, string ContractNumber, string Title,
    string PartyType, string PartyName, string ContractType,
    DateTime StartDate, DateTime? EndDate,
    decimal Value, string Status, DateTime CreatedAt,
    bool IsSigned, bool IsPartySigned, bool HasAttachment);

public record ContractPublicDto(
    string ContractNumber, string Title, string OrgName, string? OrgLogoUrl, string PartyName, string PartyType,
    string ContractType, DateTime StartDate, DateTime? EndDate, decimal Value,
    string Status, string? Notes, IReadOnlyList<ContractLineDto> Lines,
    string? OrgSignatureType, string? OrgSignatureName, string? OrgSignatureData, DateTime? OrgSignedAt,
    bool IsExpired, bool IsUsed,
    Guid ContractId, bool HasCustomPdf);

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

public record SignContractRequest(string? SignatureType, string? SignatureName, string? SignatureData);

public record ContractTemplateLineDto(Guid Id, string Description, decimal Qty, decimal UnitPrice);

public record ContractTemplateDto(
    Guid Id, string Name, string? Description, string ContractType,
    string? DefaultNotes, int RenewalAlertDays, decimal DefaultValue,
    DateTime CreatedAt, IReadOnlyList<ContractTemplateLineDto> Lines);

public record ContractTemplateLineRequest(string Description, decimal Qty, decimal UnitPrice);

public record CreateContractTemplateRequest(
    string Name, string? Description, string ContractType,
    string? DefaultNotes, int RenewalAlertDays, decimal DefaultValue,
    List<ContractTemplateLineRequest> Lines);

public record ApprovalStepDto(Guid Id, int Order, string ApproverName, string ApproverEmail);

public record ApprovalPolicyDto(Guid? Id, bool IsEnabled, decimal? RequireAboveValue, IReadOnlyList<ApprovalStepDto> Steps);

public record ApprovalStepRequest(string ApproverName, string ApproverEmail, int Order);

public record SaveApprovalPolicyRequest(bool IsEnabled, decimal? RequireAboveValue, List<ApprovalStepRequest> Steps);

public record ContractApprovalDto(
    Guid Id, Guid ContractId, string ContractNumber, string Title,
    string PartyName, string ContractType, decimal Value,
    string ApprovalStatus, string? Notes, DateTime RequestedAt,
    DateTime? DecidedAt, string? DecidedByName);

public record ContractHistoryDto(
    Guid Id, string EventType, string Description, string? Actor, DateTime OccurredAt);

public record DecideApprovalRequest(string? Notes, string? DecidedByName, string? SignatureType, string? SignatureName, string? SignatureData);

// ── Amendment & Clause DTOs ───────────────────────────────────────────────────

public record ContractAmendmentDto(Guid Id, int VersionNumber, string Description, string ChangeType, string? AmendedBy, DateTime AmendedAt);

public record AmendContractRequest(
    string Description, string ChangeType, string? AmendedBy,
    string? Title, string? Notes, decimal? Value, DateTime? EndDate);

public record ContractClauseDto(Guid Id, string Title, string Content, string Category, DateTime CreatedAt);

public record SaveClauseRequest(string Title, string Content, string Category);

// ── Bulk / Integration DTOs ───────────────────────────────────────────────────

public record BulkPartyRequest(Guid? PartyId, string PartyName);

public record BulkCreateContractsRequest(
    Guid? TemplateId, string ContractType, DateTime StartDate, DateTime? EndDate,
    decimal Value, int RenewalAlertDays, string? Notes, string PartyType,
    List<BulkPartyRequest> Parties, List<ContractLineRequest> Lines);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IContractsService
{
    Task<IReadOnlyList<ContractSummaryDto>> GetAll(CancellationToken ct);
    Task<IReadOnlyList<ContractSummaryDto>> GetByPartyName(Guid tenantId, string partyName, CancellationToken ct);
    Task<ContractDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateContractRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateContractRequest request, CancellationToken ct);
    Task Sign(Guid id, SignContractRequest request, CancellationToken ct);
    Task Terminate(Guid id, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<Guid> Renew(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ContractHistoryDto>> GetHistory(Guid contractId, CancellationToken ct);
    Task<IReadOnlyList<ContractSummaryDto>> GetDueForRenewal(int withinDays, CancellationToken ct);
    Task SaveAttachmentState(Guid id, bool hasCustomPdf, CancellationToken ct);
    Task<string> CreateSigningToken(Guid contractId, string orgName, CancellationToken ct);
    Task<ContractPublicDto?> GetBySigningToken(string token, CancellationToken ct);
    Task<bool> SignByToken(string token, SignContractRequest request, CancellationToken ct);

    Task<IReadOnlyList<ContractTemplateDto>> GetAllTemplates(CancellationToken ct);
    Task<ContractTemplateDto?> GetTemplateById(Guid id, CancellationToken ct);
    Task<Guid> CreateTemplate(Guid tenantId, CreateContractTemplateRequest request, CancellationToken ct);
    Task UpdateTemplate(Guid id, CreateContractTemplateRequest request, CancellationToken ct);
    Task DeleteTemplate(Guid id, CancellationToken ct);

    Task<ApprovalPolicyDto> GetApprovalPolicy(CancellationToken ct);
    Task SaveApprovalPolicy(Guid tenantId, SaveApprovalPolicyRequest request, CancellationToken ct);
    Task SubmitForApproval(Guid contractId, CancellationToken ct);
    Task<IReadOnlyList<ContractApprovalDto>> GetPendingApprovals(CancellationToken ct);
    Task<IReadOnlyList<ContractApprovalDto>> GetApprovalHistory(CancellationToken ct);
    Task ApproveContract(Guid contractId, DecideApprovalRequest request, CancellationToken ct);
    Task RejectContract(Guid contractId, DecideApprovalRequest request, CancellationToken ct);

    // Amendment tracking
    Task<Guid> AmendContract(Guid contractId, Guid tenantId, AmendContractRequest request, CancellationToken ct);
    Task<IReadOnlyList<ContractAmendmentDto>> GetAmendments(Guid contractId, CancellationToken ct);

    // Clause library
    Task<IReadOnlyList<ContractClauseDto>> GetAllClauses(CancellationToken ct);
    Task<Guid> CreateClause(Guid tenantId, SaveClauseRequest request, CancellationToken ct);
    Task UpdateClause(Guid id, SaveClauseRequest request, CancellationToken ct);
    Task DeleteClause(Guid id, CancellationToken ct);

    // Bulk generation
    Task<IReadOnlyList<Guid>> BulkCreate(Guid tenantId, BulkCreateContractsRequest request, CancellationToken ct);
}
