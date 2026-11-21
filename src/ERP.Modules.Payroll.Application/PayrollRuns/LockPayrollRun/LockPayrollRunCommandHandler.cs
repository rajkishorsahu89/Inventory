using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.LockPayrollRun;

public class LockPayrollRunCommandHandler : IRequestHandler<LockPayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public LockPayrollRunCommandHandler(
        IPayrollRunRepository payrollRunRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(LockPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRunRepository.GetById(request.RunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        run.Lock(_currentUserContext.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
