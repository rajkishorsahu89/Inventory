using ERP.Modules.Tax.Application.TaxDeclarations.AutoSubmitDraftDeclarations;
using ERP.Modules.Tax.Domain.ProofUploadWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.CloseProofUploadWindow;

public class CloseProofUploadWindowCommandHandler : IRequestHandler<CloseProofUploadWindowCommand>
{
    private readonly IProofUploadWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;

    public CloseProofUploadWindowCommandHandler(IProofUploadWindowRepository repository, IUnitOfWork unitOfWork, IMediator mediator)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
    }

    public async Task Handle(CloseProofUploadWindowCommand request, CancellationToken cancellationToken)
    {
        var window = await _repository.GetById(request.WindowId, cancellationToken)
            ?? throw new InvalidOperationException("Proof upload window not found.");
        window.Close(request.ClosedByUserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Auto-submit any draft declarations when the proof upload window closes.
        await _mediator.Send(new AutoSubmitDraftDeclarationsCommand(window.FinancialYearStartYear), cancellationToken);
    }
}
