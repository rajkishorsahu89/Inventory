using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.ReversePayrollRun;

public class ReversePayrollRunCommandHandler : IRequestHandler<ReversePayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReversePayrollRunCommandHandler(IPayrollRunRepository payrollRunRepository, IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReversePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var payrollRun = await _payrollRunRepository.GetById(request.PayrollRunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        payrollRun.Reverse(request.Reason);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
