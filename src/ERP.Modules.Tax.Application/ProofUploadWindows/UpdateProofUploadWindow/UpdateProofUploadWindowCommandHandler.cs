using ERP.Modules.Tax.Domain.ProofUploadWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.UpdateProofUploadWindow;

public class UpdateProofUploadWindowCommandHandler : IRequestHandler<UpdateProofUploadWindowCommand>
{
    private readonly IProofUploadWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProofUploadWindowCommandHandler(IProofUploadWindowRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateProofUploadWindowCommand request, CancellationToken cancellationToken)
    {
        var window = await _repository.GetById(request.WindowId, cancellationToken)
            ?? throw new InvalidOperationException("Proof upload window not found.");
        window.UpdateSchedule(request.StartsAt, request.EndsAt);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
