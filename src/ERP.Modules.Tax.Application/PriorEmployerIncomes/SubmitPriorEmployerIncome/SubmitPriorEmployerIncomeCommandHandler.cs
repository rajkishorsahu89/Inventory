using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.SubmitPriorEmployerIncome;

public class SubmitPriorEmployerIncomeCommandHandler : IRequestHandler<SubmitPriorEmployerIncomeCommand, Guid>
{
    private readonly IPriorEmployerIncomeRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitPriorEmployerIncomeCommandHandler(
        IPriorEmployerIncomeRepository repository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SubmitPriorEmployerIncomeCommand request, CancellationToken cancellationToken)
    {
        var entry = PriorEmployerIncome.Submit(
            _tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear, request.EmployerName, request.IncomeEarned, request.TaxDeducted);

        await _repository.Add(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.Id;
    }
}
