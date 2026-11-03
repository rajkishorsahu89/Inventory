using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.CloseProofUploadWindow;

public record CloseProofUploadWindowCommand(Guid WindowId, Guid ClosedByUserId) : IRequest;
