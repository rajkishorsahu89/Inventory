using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.GetAllProofUploadWindows;

public record GetAllProofUploadWindowsQuery : IRequest<IReadOnlyList<ProofUploadWindowDto>>;
