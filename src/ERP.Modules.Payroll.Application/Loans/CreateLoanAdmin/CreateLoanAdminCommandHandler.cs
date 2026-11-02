using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Loans;
using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.CreateLoanAdmin;

public class CreateLoanAdminCommandHandler : IRequestHandler<CreateLoanAdminCommand, Guid>
{
    private readonly ILoanRepository _loanRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLoanAdminCommandHandler(
        ILoanRepository loanRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _loanRepository = loanRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateLoanAdminCommand request, CancellationToken cancellationToken)
    {
        var loan = Loan.CreateByAdmin(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.PrincipalAmount,
            request.MonthlyEmi,
            request.TenureMonths,
            request.InterestRateAnnual,
            request.Purpose,
            request.DisbursedOn,
            _currentUserContext.UserId);

        await _loanRepository.Add(loan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return loan.Id;
    }
}
