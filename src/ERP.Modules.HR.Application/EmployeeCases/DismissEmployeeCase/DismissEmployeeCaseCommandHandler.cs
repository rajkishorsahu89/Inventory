using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.EmployeeCases;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.DismissEmployeeCase;

public class DismissEmployeeCaseCommandHandler : IRequestHandler<DismissEmployeeCaseCommand>
{
    private readonly IEmployeeCaseRepository _caseRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public DismissEmployeeCaseCommandHandler(
        IEmployeeCaseRepository caseRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _caseRepository = caseRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DismissEmployeeCaseCommand request, CancellationToken cancellationToken)
    {
        var employeeCase = await _caseRepository.GetById(request.CaseId, cancellationToken)
            ?? throw new DomainException("Case not found.");

        employeeCase.Dismiss(_currentUserContext.UserId, request.ResolutionNotes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
