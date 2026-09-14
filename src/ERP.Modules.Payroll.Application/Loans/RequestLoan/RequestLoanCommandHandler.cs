using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Loans;
using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.RequestLoan;

public class RequestLoanCommandHandler : IRequestHandler<RequestLoanCommand, Guid>
{
    private readonly ILoanRepository _loanRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RequestLoanCommandHandler(ILoanRepository loanRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _loanRepository = loanRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(RequestLoanCommand request, CancellationToken cancellationToken)
    {
        // Checked here rather than left to the filtered unique index alone — a
        // second Pending request is still allowed to exist (it just can't later
        // be approved while another loan is Active), but blocking it this early
        // gives the employee a clean answer instead of a confusing later rejection.
        if (await _loanRepository.HasActiveLoan(request.EmployeeId, cancellationToken))
            throw new DomainException("This employee already has an active loan.");

        var loan = Loan.Request(_tenantContext.TenantId, request.EmployeeId, request.PrincipalAmount, request.MonthlyEmi, request.Purpose);

        await _loanRepository.Add(loan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return loan.Id;
    }
}
