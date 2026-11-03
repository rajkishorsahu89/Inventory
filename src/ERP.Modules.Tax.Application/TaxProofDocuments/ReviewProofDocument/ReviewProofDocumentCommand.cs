using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.ReviewProofDocument;

public enum ProofDocumentReviewAction { Accept, Reject, RequestResubmit }

public record ReviewProofDocumentCommand(Guid DocumentId, ProofDocumentReviewAction Action, string? Note) : IRequest;
