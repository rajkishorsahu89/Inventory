using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.UpdateDeclarationWindow;

public class UpdateDeclarationWindowCommandHandler : IRequestHandler<UpdateDeclarationWindowCommand>
{
    private readonly ITaxDeclarationWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDeclarationWindowCommandHandler(ITaxDeclarationWindowRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateDeclarationWindowCommand request, CancellationToken cancellationToken)
    {
        var window = await _repository.GetById(request.WindowId, cancellationToken)
            ?? throw new InvalidOperationException("Declaration window not found.");
        window.UpdateSchedule(request.StartsAt, request.EndsAt);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
