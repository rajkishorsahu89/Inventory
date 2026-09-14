using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.RejectDeclaration;

public class RejectDeclarationCommandHandler : IRequestHandler<RejectDeclarationCommand>
{
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectDeclarationCommandHandler(
        IEmployeeTaxDeclarationRepository declarationRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _declarationRepository = declarationRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectDeclarationCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarationRepository.GetById(request.DeclarationId, cancellationToken)
            ?? throw new DomainException("Declaration not found.");

        declaration.Reject(_currentUserContext.UserId, request.Reason);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
