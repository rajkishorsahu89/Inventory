using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Loans.ApproveLoan;
using ERP.Modules.Payroll.Application.Loans.CreateLoanAdmin;
using ERP.Modules.Payroll.Application.Loans.GetLoanById;
using ERP.Modules.Payroll.Application.Loans.GetLoanRepaymentSchedule;
using ERP.Modules.Payroll.Application.Loans.GetLoans;
using ERP.Modules.Payroll.Application.Loans.GetLoansForEmployee;
using ERP.Modules.Payroll.Application.Loans.GetPendingLoans;
using ERP.Modules.Payroll.Application.Loans.RejectLoan;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/loans")]
[Authorize]
[RequireModule("PAYROLL")]
public class LoansController : ControllerBase
{
    private readonly IMediator _mediator;

    public LoansController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Loan.View")]
    public async Task<ActionResult<IReadOnlyList<LoanDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLoansQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Loan.View")]
    public async Task<ActionResult<LoanDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var loan = await _mediator.Send(new GetLoanByIdQuery(id), cancellationToken);
        return loan is null ? NotFound() : Ok(loan);
    }

    [HttpGet("{id:guid}/repayment-schedule")]
    [RequirePermission("Loan.View")]
    public async Task<ActionResult<IReadOnlyList<LoanRepaymentScheduleItemDto>>> GetRepaymentSchedule(
        Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLoanRepaymentScheduleQuery(id), cancellationToken));

    [HttpGet("pending")]
    [RequirePermission("Loan.View")]
    public async Task<ActionResult<IReadOnlyList<LoanDto>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPendingLoansQuery(), cancellationToken));

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Loan.View")]
    public async Task<ActionResult<IReadOnlyList<LoanDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLoansForEmployeeQuery(employeeId), cancellationToken));

    [HttpPost]
    [RequirePermission("Loan.Approve")]
    public async Task<ActionResult<Guid>> Create(CreateLoanAdminCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("Loan.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveLoanCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Loan.Approve")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectLoanCommand(id), cancellationToken);
        return NoContent();
    }
}
