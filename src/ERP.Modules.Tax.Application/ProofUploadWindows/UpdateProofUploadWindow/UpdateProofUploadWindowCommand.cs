using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.UpdateProofUploadWindow;

public record UpdateProofUploadWindowCommand(Guid WindowId, DateTime StartsAt, DateTime EndsAt) : IRequest;
