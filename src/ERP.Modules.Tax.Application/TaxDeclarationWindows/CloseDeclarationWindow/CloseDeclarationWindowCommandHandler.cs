using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.CloseDeclarationWindow;

public class CloseDeclarationWindowCommandHandler : IRequestHandler<CloseDeclarationWindowCommand>
{
    private readonly ITaxDeclarationWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CloseDeclarationWindowCommandHandler(ITaxDeclarationWindowRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CloseDeclarationWindowCommand request, CancellationToken cancellationToken)
    {
        var window = await _repository.GetById(request.WindowId, cancellationToken)
            ?? throw new DomainException("Declaration window not found.");

        window.Close(request.ClosedByUserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
