using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.DeleteProofDocument;

public record DeleteProofDocumentCommand(Guid DocumentId, Guid RequestedByEmployeeId) : IRequest;
