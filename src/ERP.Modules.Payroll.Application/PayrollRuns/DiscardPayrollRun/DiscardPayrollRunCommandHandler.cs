using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.DiscardPayrollRun;

public class DiscardPayrollRunCommandHandler : IRequestHandler<DiscardPayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DiscardPayrollRunCommandHandler(
        IPayrollRunRepository payrollRunRepository,
        ILoanRepository loanRepository,
        IReimbursementClaimRepository claimRepository,
        IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _loanRepository = loanRepository;
        _claimRepository = claimRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DiscardPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var payrollRun = await _payrollRunRepository.GetById(request.PayrollRunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        payrollRun.Discard();

        await LoanRepaymentReversal.Apply(payrollRun.Items, _loanRepository, cancellationToken);
        await ClaimPaymentReversal.Apply(payrollRun.Id, _claimRepository, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
