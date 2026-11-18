namespace ERP.Api.Documents;

public record ContractLineModel(string Description, decimal Qty, decimal UnitPrice, decimal Amount);

public record ContractPdfModel(
    string OrganisationName,
    string? OrganisationAddress,
    string? OrganisationPhone,
    string? OrganisationEmail,
    string? OrganisationPan,
    string ContractNumber,
    string Title,
    string PartyName,
    string PartyType,
    string ContractType,
    DateTime StartDate,
    DateTime? EndDate,
    decimal Value,
    string Status,
    string? Notes,
    IReadOnlyList<ContractLineModel> Lines,
    string? SignatureType,
    string? SignatureName,
    string? SignatureData,
    DateTime? SignedAt,
    string? PartySignatureType,
    string? PartySignatureName,
    string? PartySignatureData,
    DateTime? PartySignedAt,
    string? PartyEmployeeCode = null,
    string? PartyEmail = null);
