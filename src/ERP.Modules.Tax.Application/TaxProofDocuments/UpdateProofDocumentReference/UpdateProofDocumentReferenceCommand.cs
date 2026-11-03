using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.UpdateProofDocumentReference;

public record UpdateProofDocumentReferenceCommand(Guid DocumentId, Guid EmployeeId, string? ReferenceNumber) : IRequest;
