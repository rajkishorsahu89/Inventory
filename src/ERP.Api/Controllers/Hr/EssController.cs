using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Application.Attendance.CheckIn;
using ERP.Modules.HR.Application.Attendance.CheckOut;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Employees.GetMyProfile;
using ERP.Modules.HR.Application.Leave.CancelLeave;
using ERP.Modules.HR.Application.Leave.GetLeaveBalance;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Leave.RequestLeave;
using ERP.Modules.HR.Application.Performance.Goals;
using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Api.Documents;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.Leave;
using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Loans.GetLoansForEmployee;
using ERP.Modules.Payroll.Application.Loans.RequestLoan;
using ERP.Modules.Payroll.Application.Payslips;
using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;
using ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;
using ERP.Modules.Payroll.Domain.Reimbursements;
using ERP.Modules.Payroll.Application.Payslips.GetMyPayslips;
using ERP.Modules.Payroll.Application.Payslips.GetPayslip;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetDeclarationForEmployee;
using ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Employee Self Service (§9 Phase 1 / §2 HRMS taxonomy). Every action resolves the
// caller's own EmployeeId server-side via GetMyProfileQuery — never from a
// client-supplied id — and reuses the exact same Attendance/Leave commands the HR
// admin controllers use, just with a server-resolved (not client-supplied) target.
[ApiController]
[Route("api/ess/me")]
[Authorize]
[RequireModule("HR")]
public class EssController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PayslipPdfBuilder _payslipPdfBuilder;

    public EssController(IMediator mediator, PayslipPdfBuilder payslipPdfBuilder)
    {
        _mediator = mediator;
        _payslipPdfBuilder = payslipPdfBuilder;
    }

    private async Task<EmployeeDto> ResolveMe(CancellationToken cancellationToken)
        => await _mediator.Send(new GetMyProfileQuery(), cancellationToken)
            ?? throw new DomainException("No employee record is linked to your account yet.");

    [HttpGet]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<EmployeeDto>> GetMyProfile(CancellationToken cancellationToken)
        => Ok(await ResolveMe(cancellationToken));

    [HttpGet("attendance")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetMyAttendance(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetAttendanceForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("attendance/check-in")]
    [RequirePermission("ESS.CheckIn")]
    public async Task<ActionResult<Guid>> CheckIn(CheckInRequest body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new CheckInCommand(me.Id, body.Source), cancellationToken));
    }

    [HttpPost("attendance/check-out")]
    [RequirePermission("ESS.CheckIn")]
    public async Task<IActionResult> CheckOut(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var history = await _mediator.Send(new GetAttendanceForEmployeeQuery(me.Id), cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var openRecord = history.FirstOrDefault(a => a.Date == today && a.CheckOutAt is null)
            ?? throw new DomainException("No open check-in found for today.");

        await _mediator.Send(new CheckOutCommand(openRecord.Id), cancellationToken);
        return NoContent();
    }

    [HttpGet("leave")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetMyLeave(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetLeaveRequestsForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("leave")]
    [RequirePermission("ESS.RequestLeave")]
    public async Task<ActionResult<Guid>> RequestLeave(RequestLeaveBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new RequestLeaveCommand(me.Id, body.LeaveType, body.StartDate, body.EndDate, body.Reason);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpGet("leave/balance")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveBalanceDto>>> GetMyLeaveBalance([FromQuery] int? year, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetLeaveBalanceQuery(me.Id, year ?? DateTime.UtcNow.Year), cancellationToken));
    }

    [HttpPost("leave/{id:guid}/cancel")]
    [RequirePermission("ESS.RequestLeave")]
    public async Task<IActionResult> CancelLeave(Guid id, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);

        // Ownership check: GetLeaveRequestsForEmployeeQuery is already scoped to
        // "me", so confirming the id is in that list is enough to prove it's mine
        // before cancelling — an employee must never be able to cancel someone
        // else's request just by guessing its id.
        var myLeave = await _mediator.Send(new GetLeaveRequestsForEmployeeQuery(me.Id), cancellationToken);
        if (myLeave.All(l => l.Id != id))
            throw new DomainException("You can only cancel your own leave requests.");

        await _mediator.Send(new CancelLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    // Payslip data belongs to the Payroll module — [RequireModule("PAYROLL")] here
    // layers on top of the controller-level [RequireModule("HR")], so an org
    // without Payroll can't reach these two even though the rest of ESS is HR-only.
    [HttpGet("payslips")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<PayslipSummaryDto>>> GetMyPayslips(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetMyPayslipsQuery(me.Id), cancellationToken));
    }

    [HttpGet("payslips/{payrollRunId:guid}")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<PayslipDto>> GetMyPayslip(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var payslip = await _mediator.Send(new GetPayslipQuery(me.Id, payrollRunId), cancellationToken);
        return payslip is null ? NotFound() : Ok(payslip);
    }

    [HttpGet("payslips/{payrollRunId:guid}/pdf")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<IActionResult> GetMyPayslipPdf(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var pdf = await _payslipPdfBuilder.Build(me.Id, payrollRunId, cancellationToken);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", $"Payslip-{payrollRunId}.pdf");
    }

    // Loan data belongs to the Payroll module — same [RequireModule("PAYROLL")]
    // layering as payslips above.
    [HttpGet("loans")]
    [RequirePermission("ESS.RequestLoan")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<LoanDto>>> GetMyLoans(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetLoansForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("loans")]
    [RequirePermission("ESS.RequestLoan")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<Guid>> RequestLoan(RequestLoanBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new RequestLoanCommand(me.Id, body.PrincipalAmount, body.MonthlyEmi, body.Purpose);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    // Reimbursement claim data belongs to the Payroll module — same
    // [RequireModule("PAYROLL")] layering as loans/payslips above.
    [HttpGet("reimbursement-claims")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementClaimDto>>> GetMyClaims(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetClaimsForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("reimbursement-claims")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<Guid>> SubmitClaim(SubmitClaimBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new SubmitClaimCommand(me.Id, body.Category, body.Amount, body.ClaimDate, body.Description);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    // Tax declaration data belongs to the Tax module — an extra [RequireModule]
    // layered on top of the controller-level [RequireModule("HR")], same reasoning
    // as payslips/loans/reimbursements above (all cross a module boundary this way).
    [HttpGet("tax-declaration")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<EmployeeTaxDeclarationDto?>> GetMyTaxDeclaration(
        [FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        return Ok(await _mediator.Send(new GetDeclarationForEmployeeQuery(me.Id, fy), cancellationToken));
    }

    [HttpPost("tax-declaration")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<Guid>> SubmitMyTaxDeclaration(SubmitTaxDeclarationBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new SubmitDeclarationCommand(
            me.Id, body.FinancialYearStartYear, body.RentPaidAnnual, body.IsMetroCity,
            body.Section80CAmount, body.Section80DSelfAndFamily, body.Section80DParents, body.Regime);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpGet("goals")]
    [RequirePermission("Goal.ManageOwn")]
    public async Task<ActionResult<IReadOnlyList<GoalDto>>> GetMyGoals(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyGoalsQuery(), cancellationToken));

    [HttpPost("goals")]
    [RequirePermission("Goal.ManageOwn")]
    public async Task<ActionResult<Guid>> CreateGoal(CreateGoalRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateGoalCommand(body.Title, body.Description, body.DueDate), cancellationToken));

    [HttpPut("goals/{id:guid}/progress")]
    [RequirePermission("Goal.ManageOwn")]
    public async Task<IActionResult> UpdateGoalProgress(Guid id, UpdateGoalProgressRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateGoalProgressCommand(id, body.ProgressPercent), cancellationToken);
        return NoContent();
    }

    [HttpPost("goals/{id:guid}/cancel")]
    [RequirePermission("Goal.ManageOwn")]
    public async Task<IActionResult> CancelGoal(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelGoalCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("reviews")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetMyReviews(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyReviewsQuery(), cancellationToken));

    [HttpPost("reviews/{id:guid}/acknowledge")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<IActionResult> AcknowledgeReview(Guid id, AcknowledgeReviewRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AcknowledgeReviewCommand(id, body.EmployeeComments), cancellationToken);
        return NoContent();
    }
}

public record CreateGoalRequest(string Title, string? Description, DateOnly? DueDate);

public record UpdateGoalProgressRequest(int ProgressPercent);

public record AcknowledgeReviewRequest(string? EmployeeComments);

public record CheckInRequest(AttendanceSource Source);

public record RequestLeaveBody(LeaveType LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason);

public record RequestLoanBody(decimal PrincipalAmount, decimal MonthlyEmi, string Purpose);

public record SubmitClaimBody(ReimbursementCategory Category, decimal Amount, DateOnly ClaimDate, string Description);

public record SubmitTaxDeclarationBody(
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal Section80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    TaxRegime Regime);
