using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.AddPriorEmployerIncomeForEmployee;

// The admin-entry path: HR has already collected and reviewed the employee's
// Form 12B on paper, so the row is created and verified in the same step rather
// than routed through the Submitted -> Verify pending queue (see
// SubmitPriorEmployerIncome for the employee self-service path, which does go
// through that queue).
public class AddPriorEmployerIncomeForEmployeeCommandHandler : IRequestHandler<AddPriorEmployerIncomeForEmployeeCommand, Guid>
{
    private readonly IPriorEmployerIncomeRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AddPriorEmployerIncomeForEmployeeCommandHandler(
        IPriorEmployerIncomeRepository repository, ITenantContext tenantContext, ICurrentUserContext currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddPriorEmployerIncomeForEmployeeCommand request, CancellationToken cancellationToken)
    {
        var entry = PriorEmployerIncome.Submit(
            _tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear, request.EmployerName, request.IncomeEarned, request.TaxDeducted);
        entry.Verify(_currentUser.UserId);

        await _repository.Add(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.Id;
    }
}
