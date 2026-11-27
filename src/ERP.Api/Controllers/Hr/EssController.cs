using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Application.Employees.Dependents;
using ERP.Modules.HR.Application.Employees.Nominations;
using ERP.Modules.Benefits.Application.InsuranceEnrollments;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.CancelEnrollment;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.EnrolInInsurance;
using ERP.Modules.Benefits.Application.InsuranceEnrollments.GetMyEnrollments;
using ERP.Modules.Benefits.Application.InsurancePlans;
using ERP.Modules.Benefits.Application.InsurancePlans.GetActivePlans;
using ERP.Modules.HR.Application.Attendance.CheckIn;
using ERP.Modules.HR.Application.Attendance.CheckOut;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Assets;
using ERP.Modules.HR.Application.Assets.AcknowledgeAsset;
using ERP.Modules.HR.Application.Assets.GetAssetsForEmployee;
using ERP.Modules.HR.Application.Onboarding;
using ERP.Modules.HR.Application.Certifications;
using ERP.Modules.HR.Application.Certifications.AddCertification;
using ERP.Modules.HR.Application.Certifications.DeleteCertification;
using ERP.Modules.HR.Application.Certifications.GetCertificationsForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;
using ERP.Modules.HR.Application.EmployeeCases.GetMyGrievances;
using ERP.Modules.HR.Application.EmployeeSkills;
using ERP.Modules.HR.Application.EmployeeSkills.GetEmployeeSkillsForEmployee;
using ERP.Modules.HR.Application.EmployeeSkills.RemoveEmployeeSkill;
using ERP.Modules.HR.Application.EmployeeSkills.SelfReportSkill;
using ERP.Modules.HR.Application.Surveys;
using ERP.Modules.HR.Application.Surveys.GetActiveSurveysForEmployee;
using ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;
using ERP.Modules.HR.Application.Training.GetMyEnrollments;
using TrainingEnrollmentDto = ERP.Modules.HR.Application.Training.EnrollmentDto;
using GetMyTrainingEnrollmentsQuery = ERP.Modules.HR.Application.Training.GetMyEnrollments.GetMyTrainingEnrollmentsQuery;
using SurveyAnswerItem = ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse.SurveyAnswerItem;
using ERP.Modules.HR.Application.Employees.Documents;
using ERP.Modules.HR.Application.Employees.GetMyProfile;
using ERP.Modules.HR.Application.Employees.UpdateMyPersonalDetails;
using ERP.Modules.HR.Application.Leave.CancelLeave;
using ERP.Modules.HR.Application.Leave.GetLeaveBalance;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Leave.RequestLeave;
using ERP.Modules.HR.Application.Performance.Goals;
using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Api.Documents;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.EmployeeCases;
using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Loans.GetLoansForEmployee;
using ERP.Modules.Payroll.Application.Loans.RequestLoan;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForFinancialYear;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Application.SalaryRevisions.RequestSalaryRevision;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Application.Payslips;
using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Application.Reimbursements.DeleteReceipt;
using ERP.Modules.Payroll.Application.Reimbursements.DownloadReceipt;
using ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;
using ERP.Modules.Payroll.Application.Reimbursements.GetReceiptsForClaim;
using ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;
using ERP.Modules.Payroll.Application.Reimbursements.UploadReceipt;
using ERP.Modules.Payroll.Domain.Reimbursements;
using ERP.Modules.Payroll.Application.Payslips.GetMyPayslips;
using ERP.Modules.Payroll.Application.Payslips.GetPayslip;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Application.PriorEmployerIncomes;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.AmendPriorEmployerIncome;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPriorEmployerIncomesForEmployee;
using ERP.Modules.Tax.Application.PriorEmployerIncomes.SubmitPriorEmployerIncome;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Application.TaxDeclarations.GetDeclarationForEmployee;
using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.GetActiveWindow;
using ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;
using ERP.Modules.Tax.Application.TaxDeclarations.SaveDraftDeclaration;
using ERP.Modules.Tax.Application.TaxProofDocuments;
using ERP.Modules.Tax.Application.TaxProofDocuments.DeleteProofDocument;
using ERP.Modules.Tax.Application.TaxProofDocuments.SaveProofDraft;
using ERP.Modules.Tax.Application.TaxProofDocuments.SubmitProofs;
using ERP.Modules.Tax.Application.TaxProofDocuments.UpdateProofDocumentReference;
using ERP.Modules.Tax.Application.TaxProofDocuments.UploadProofDocument;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.HR.Application.ShiftRota;
using ERP.Modules.HR.Application.ShiftRota.GetShiftRota;
using ERP.Modules.Benefits.Application.PfCalculation;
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
    private readonly Form16PdfBuilder _form16PdfBuilder;
    private readonly ITaxCalculationService _taxCalculationService;
    private readonly IPfCalculationService _pfCalculationService;
    private readonly ITaxProofDocumentReadService _proofDocReadService;
    private readonly IEmployeeProofSubmissionReadService _proofSubmissionReadService;

    public EssController(IMediator mediator, PayslipPdfBuilder payslipPdfBuilder, Form16PdfBuilder form16PdfBuilder, ITaxCalculationService taxCalculationService, IPfCalculationService pfCalculationService, ITaxProofDocumentReadService proofDocReadService, IEmployeeProofSubmissionReadService proofSubmissionReadService)
    {
        _mediator = mediator;
        _payslipPdfBuilder = payslipPdfBuilder;
        _form16PdfBuilder = form16PdfBuilder;
        _taxCalculationService = taxCalculationService;
        _pfCalculationService = pfCalculationService;
        _proofDocReadService = proofDocReadService;
        _proofSubmissionReadService = proofSubmissionReadService;
    }

    private async Task<EmployeeDto> ResolveMe(CancellationToken cancellationToken)
        => await _mediator.Send(new GetMyProfileQuery(), cancellationToken)
            ?? throw new DomainException("No employee record is linked to your account yet.");

    [HttpGet]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<EmployeeDto>> GetMyProfile(CancellationToken cancellationToken)
        => Ok(await ResolveMe(cancellationToken));

    // Deliberately narrower than EmployeesController.UpdatePersonalDetails
    // (admin-only) — an employee can update how to reach them, not the HR-verified
    // fields (DOB, gender, marital status, blood group, national ID, PAN, state,
    // bank details), which stay admin-only. See UpdateMyPersonalDetailsCommandHandler.
    [HttpPut("personal-details")]
    [RequirePermission("ESS.UpdateOwnProfile")]
    public async Task<IActionResult> UpdateMyPersonalDetails(UpdateMyPersonalDetailsRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateMyPersonalDetailsCommand(
                body.PersonalPhone, body.PersonalEmail, body.Address,
                body.EmergencyContactName, body.EmergencyContactRelationship, body.EmergencyContactPhone),
            cancellationToken);
        return NoContent();
    }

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
        return Ok(await _mediator.Send(new CheckInCommand(me.Id, body.Source, body.Latitude, body.Longitude), cancellationToken));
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

    [HttpGet("shift-rota")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<ShiftRotaEntryDto>>> GetMyShiftRota(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromServices] IShiftRotaReadService shiftRotaReadService,
        CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var all = await shiftRotaReadService.GetByDateRange(from, to, cancellationToken);
        return Ok(all.Where(e => e.EmployeeId == me.Id).ToList());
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

    // The employee's current fixed pay structure — same Payroll-module layering
    // as payslips above.
    [HttpGet("salary-structure")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<SalaryStructureDto?>> GetMySalaryStructure(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetSalaryStructureQuery(me.Id), cancellationToken));
    }

    [HttpPost("salary-revision/request")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<IActionResult> RequestSalaryRevision(
        [FromBody] RequestSalaryRevisionBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var id = await _mediator.Send(new RequestSalaryRevisionCommand(
            me.Id,
            body.ProposedBasic,
            body.ProposedHra,
            body.ProposedSpecialAllowance,
            DateOnly.Parse(body.EffectiveFrom),
            body.Reason), cancellationToken);
        return Ok(new { id });
    }

    // Month-by-month earnings and tax deducted for a financial year — the same
    // Completed-PayrollItem history Form16PdfBuilder sums for its annual breakup,
    // exposed here so an employee can see their own earnings-and-tax trend rather
    // than opening one payslip at a time.
    [HttpGet("earnings")]
    [RequirePermission("ESS.View")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<PayrollItemPeriodDto>>> GetMyEarnings(
        [FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        return Ok(await _mediator.Send(new GetPayrollItemsForFinancialYearQuery(me.Id, fy), cancellationToken));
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

    // Insurance data belongs to the Benefits module — same [RequireModule] layering
    // as loans/payslips above.
    [HttpGet("insurance/plans")]
    [RequirePermission("ESS.EnrolInsurance")]
    [RequireModule("BENEFITS")]
    public async Task<ActionResult<IReadOnlyList<PlanDto>>> GetInsurancePlans(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetActivePlansQuery(), cancellationToken));

    [HttpGet("insurance/enrollments")]
    [RequirePermission("ESS.EnrolInsurance")]
    [RequireModule("BENEFITS")]
    public async Task<ActionResult<IReadOnlyList<EnrollmentDto>>> GetMyInsuranceEnrollments(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetMyEnrollmentsQuery(me.Id), cancellationToken));
    }

    [HttpPost("insurance/enrollments")]
    [RequirePermission("ESS.EnrolInsurance")]
    [RequireModule("BENEFITS")]
    public async Task<ActionResult<Guid>> EnrolInInsurance(EnrolInInsuranceBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new EnrolInInsuranceCommand(me.Id, body.PlanId), cancellationToken));
    }

    [HttpPost("insurance/enrollments/{id:guid}/cancel")]
    [RequirePermission("ESS.EnrolInsurance")]
    [RequireModule("BENEFITS")]
    public async Task<IActionResult> CancelInsuranceEnrollment(Guid id, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var mine = await _mediator.Send(new GetMyEnrollmentsQuery(me.Id), cancellationToken);
        if (mine.All(e => e.Id != id))
            throw new DomainException("You can only cancel your own insurance enrollment.");

        await _mediator.Send(new CancelEnrollmentCommand(id), cancellationToken);
        return NoContent();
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
        var command = new SubmitClaimCommand(me.Id, body.Category, body.Amount, body.ClaimDate, body.Description, body.InvoiceNumber, body.BillDate);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpGet("reimbursement-claims/{claimId:guid}/receipts")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    public async Task<ActionResult<IReadOnlyList<ReimbursementReceiptDto>>> GetMyClaimReceipts(Guid claimId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await EnsureOwnClaim(me.Id, claimId, cancellationToken);
        return Ok(await _mediator.Send(new GetReceiptsForClaimQuery(claimId), cancellationToken));
    }

    [HttpPost("reimbursement-claims/{claimId:guid}/receipts")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<Guid>> UploadMyClaimReceipt(Guid claimId, [FromForm] UploadReceiptForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        var me = await ResolveMe(cancellationToken);
        await EnsureOwnClaim(me.Id, claimId, cancellationToken);

        await using var stream = form.File.OpenReadStream();
        var receiptId = await _mediator.Send(
            new UploadReimbursementReceiptCommand(claimId, form.File.FileName, form.File.ContentType, form.File.Length, stream),
            cancellationToken);
        return Ok(receiptId);
    }

    [HttpGet("reimbursement-claims/{claimId:guid}/receipts/{receiptId:guid}/download")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    public async Task<IActionResult> DownloadMyClaimReceipt(Guid claimId, Guid receiptId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await EnsureOwnClaim(me.Id, claimId, cancellationToken);

        var download = await _mediator.Send(new DownloadReimbursementReceiptQuery(claimId, receiptId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
    }

    [HttpDelete("reimbursement-claims/{claimId:guid}/receipts/{receiptId:guid}")]
    [RequirePermission("ESS.SubmitClaim")]
    [RequireModule("PAYROLL")]
    public async Task<IActionResult> DeleteMyClaimReceipt(Guid claimId, Guid receiptId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await EnsureOwnClaim(me.Id, claimId, cancellationToken);

        await _mediator.Send(new DeleteReimbursementReceiptCommand(claimId, receiptId), cancellationToken);
        return NoContent();
    }

    // Ownership check: GetClaimsForEmployeeQuery is already scoped to "me", so
    // confirming claimId is in that list is enough to prove it's mine before
    // touching its receipts — mirrors CancelLeave's ownership check above.
    private async Task EnsureOwnClaim(Guid employeeId, Guid claimId, CancellationToken cancellationToken)
    {
        var myClaims = await _mediator.Send(new GetClaimsForEmployeeQuery(employeeId), cancellationToken);
        if (myClaims.All(c => c.Id != claimId))
            throw new DomainException("You can only manage receipts on your own claims.");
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

    [HttpPost("tax-declaration/draft")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<Guid>> SaveMyTaxDeclarationDraft(SubmitTaxDeclarationBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new SaveDraftDeclarationCommand(
            me.Id, body.FinancialYearStartYear, body.RentPaidAnnual, body.IsMetroCity,
            body.PpfAmount, body.ElssAmount, body.LifeInsurancePremiumAmount, body.HomeLoanPrincipalAmount,
            body.TuitionFeesAmount, body.OtherSection80CAmount,
            body.Section80DSelfAndFamily, body.Section80DParents, body.Regime,
            body.HomeLoanInterestAmount, body.NpsContributionAmount,
            body.EducationLoanInterestAmount, body.Donation80GAmount);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpPost("tax-declaration")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<Guid>> SubmitMyTaxDeclaration(SubmitTaxDeclarationBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new SubmitDeclarationCommand(
            me.Id, body.FinancialYearStartYear, body.RentPaidAnnual, body.IsMetroCity,
            body.PpfAmount, body.ElssAmount, body.LifeInsurancePremiumAmount, body.HomeLoanPrincipalAmount,
            body.TuitionFeesAmount, body.OtherSection80CAmount,
            body.Section80DSelfAndFamily, body.Section80DParents, body.Regime,
            body.HomeLoanInterestAmount, body.NpsContributionAmount,
            body.EducationLoanInterestAmount, body.Donation80GAmount);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    // The same annual exemption/deduction breakup Form16PdfBuilder computes (see
    // that class for the identical sum-then-call-the-tax-engine shape) — surfaced
    // here as its own read so "IT computation" can render as a page section
    // through the year, not just appear once Form 16 is generated at year-end.
    // Null (not 404) when the employee has no Completed payroll items yet for the
    // year — there's nothing to compute, not an error.
    [HttpGet("tax-computation")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<TaxComputationResponse?>> GetMyTaxComputation(
        [FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));

        var items = await _mediator.Send(new GetPayrollItemsForFinancialYearQuery(me.Id, fy), cancellationToken);

        decimal annualBasic, annualHra, annualGross, annualCtc, annualEmployeePf, annualNpsEmployer;
        bool isProjected;

        if (items.Count > 0)
        {
            // YTD actuals already earned in completed runs
            var ytdHra = items.Sum(i => i.Hra);
            var ytdGross = items.Sum(i => i.GrossPay);

            // Project remaining months using the latest run's recurring figures
            // (exclude one-off bonus so it doesn't inflate every future month)
            var last = items.OrderByDescending(i => i.PayPeriodYear).ThenByDescending(i => i.PayPeriodMonth).First();
            var monthsRemaining = Math.Max(0, FinancialYear.MonthsRemainingInFinancialYear(last.PayPeriodMonth, last.PayPeriodYear) - 1);
            var recurringGross = last.GrossPay - last.BonusAmount;

            annualBasic = last.Basic * 12;
            annualHra = ytdHra + (last.Hra * monthsRemaining);
            annualGross = ytdGross + (recurringGross * monthsRemaining);
            annualCtc = recurringGross * 12;
            annualEmployeePf = items.Sum(i => i.PfEmployeeContribution)
                + (last.PfEmployeeContribution * monthsRemaining);
            // NPS employer contribution: use current structure rate projected over the year
            var structureForNps = await _mediator.Send(new GetSalaryStructureQuery(me.Id), cancellationToken);
            annualNpsEmployer = structureForNps is not null
                ? structureForNps.NpsEmployerContribution * 12
                : 0;
            isProjected = false;
        }
        else
        {
            // No payroll has actually run for this employee yet this year — fall
            // back to a projection off their current salary structure (x12).
            var structure = await _mediator.Send(new GetSalaryStructureQuery(me.Id), cancellationToken);
            if (structure is null)
                return Ok(null);

            annualBasic = structure.Basic * 12;
            annualHra = structure.Hra * 12;
            annualGross = structure.Gross * 12;
            annualCtc = annualGross;
            var pfResult = await _pfCalculationService.Calculate(me.Id, structure.Basic, cancellationToken, structure.EmployerPfRatePct);
            annualEmployeePf = pfResult.EmployeeContribution * 12;
            annualNpsEmployer = structure.NpsEmployerContribution * 12;
            isProjected = true;
        }

        var breakup = await _taxCalculationService.GetAnnualBreakup(me.Id, fy, annualGross, annualBasic, annualHra, cancellationToken, annualEmployeePf, annualNpsEmployer);
        return Ok(new TaxComputationResponse(breakup, isProjected, annualCtc));
    }

    // Form 16 self-service — same module-crossing reasoning as tax-declaration
    // above (TAX module required on top of HR). Returns null (404) when there are
    // no Completed payroll items for the year — same behaviour as the admin-facing
    // ComplianceExportsController.GetForm16, just scoped to "me" automatically
    // instead of requiring the caller to supply an employee id.
    [HttpGet("form16")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> GetMyForm16([FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        var pdf = await _form16PdfBuilder.Build(me.Id, fy, cancellationToken);
        return pdf is null ? NotFound() : File(pdf, "application/pdf", $"Form16-FY{fy}-{fy + 1}.pdf");
    }

    // Prior-employer income/TDS for a mid-year joiner — same module-crossing
    // reasoning as tax-declaration above. Multiple rows are legitimate (a joiner
    // can have had more than one prior employer in the same FY), so this is a
    // plain list + create + amend, not a single upsert-by-FY like the declaration.
    [HttpGet("prior-employer-income")]
    [RequirePermission("ESS.SubmitPriorEmployerIncome")]
    [RequireModule("TAX")]
    public async Task<ActionResult<IReadOnlyList<PriorEmployerIncomeDto>>> GetMyPriorEmployerIncomes(
        [FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        return Ok(await _mediator.Send(new GetPriorEmployerIncomesForEmployeeQuery(me.Id, fy), cancellationToken));
    }

    [HttpPost("prior-employer-income")]
    [RequirePermission("ESS.SubmitPriorEmployerIncome")]
    [RequireModule("TAX")]
    public async Task<ActionResult<Guid>> SubmitMyPriorEmployerIncome(SubmitPriorEmployerIncomeBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var command = new SubmitPriorEmployerIncomeCommand(me.Id, body.FinancialYearStartYear, body.EmployerName, body.IncomeEarned, body.TaxDeducted);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpPost("prior-employer-income/{id:guid}/amend")]
    [RequirePermission("ESS.SubmitPriorEmployerIncome")]
    [RequireModule("TAX")]
    public async Task<IActionResult> AmendMyPriorEmployerIncome(Guid id, AmendPriorEmployerIncomeBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new AmendPriorEmployerIncomeCommand(id, me.Id, body.EmployerName, body.IncomeEarned, body.TaxDeducted), cancellationToken);
        return NoContent();
    }

    [HttpGet("tax-proof-documents")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<IReadOnlyList<TaxProofDocumentDto>>> GetMyProofDocuments(
        [FromQuery] int? financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var fy = financialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        return Ok(await _proofDocReadService.GetForEmployee(me.Id, fy, cancellationToken));
    }

    [HttpPost("tax-proof-documents")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<Guid>> UploadMyProofDocument([FromForm] UploadProofDocumentForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });
        if (string.IsNullOrWhiteSpace(form.Category))
            return BadRequest(new { error = "Category is required." });

        var me = await ResolveMe(cancellationToken);
        var currentUserId = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : Guid.Empty;
        var fy = form.FinancialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));

        using var ms = new MemoryStream();
        await form.File.CopyToAsync(ms, cancellationToken);
        var content = ms.ToArray();

        var command = new UploadProofDocumentCommand(me.Id, fy, form.Category, form.File.FileName, form.File.ContentType, content, currentUserId, form.Month, form.Year, form.ReferenceNumber);
        return Ok(await _mediator.Send(command, cancellationToken));
    }

    [HttpGet("tax-proof-documents/{id:guid}/download")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> DownloadMyProofDocument(Guid id, CancellationToken cancellationToken)
    {
        var result = await _proofDocReadService.Download(id, cancellationToken);
        if (result is null) return NotFound();
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    [HttpDelete("tax-proof-documents/{id:guid}")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> DeleteMyProofDocument(Guid id, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new DeleteProofDocumentCommand(id, me.Id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("tax-proof-documents/{id:guid}/reference-number")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> UpdateMyProofDocumentReferenceNumber(Guid id, UpdateReferenceNumberBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new UpdateProofDocumentReferenceCommand(id, me.Id, body.ReferenceNumber), cancellationToken);
        return NoContent();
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

    // Document data belongs to the same HR module as everything else on this
    // controller, but ownership still has to be proven per-request — mirrors the
    // CancelLeave/EnsureOwnClaim pattern: GetEmployeeDocumentsQuery is already
    // scoped to "me", so confirming the id is in that list is enough before
    // downloading or signing it.
    [HttpGet("documents")]
    [RequirePermission("ESS.SignDocument")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDocumentDto>>> GetMyDocuments(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetEmployeeDocumentsQuery(me.Id), cancellationToken));
    }

    [HttpGet("documents/{documentId:guid}/download")]
    [RequirePermission("ESS.SignDocument")]
    public async Task<IActionResult> DownloadMyDocument(Guid documentId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var download = await _mediator.Send(new DownloadEmployeeDocumentQuery(me.Id, documentId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
    }

    [HttpPost("documents/{documentId:guid}/sign")]
    [RequirePermission("ESS.SignDocument")]
    public async Task<IActionResult> SignMyDocument(Guid documentId, SignDocumentBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var myDocuments = await _mediator.Send(new GetEmployeeDocumentsQuery(me.Id), cancellationToken);
        if (myDocuments.All(d => d.Id != documentId))
            throw new DomainException("You can only sign your own documents.");

        await _mediator.Send(new SignEmployeeDocumentCommand(me.Id, documentId, body.SignatureName), cancellationToken);
        return NoContent();
    }

    [HttpGet("assets")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetMyAssets(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetAssetsForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("assets/{assetId:guid}/acknowledge")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> AcknowledgeAsset(Guid assetId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new AcknowledgeAssetCommand(assetId, me.Id), cancellationToken);
        return NoContent();
    }

    [HttpGet("onboarding-tasks")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<OnboardingTaskDto>>> GetMyOnboardingTasks(
        [FromServices] IOnboardingTaskReadService readService,
        CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await readService.GetForEmployee(me.Id, cancellationToken));
    }

    [HttpPost("onboarding-tasks/{taskId:guid}/complete")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> CompleteMyOnboardingTask(Guid taskId, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new CompleteOnboardingTaskCommand(me.Id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpGet("team-members")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetMyTeamMembers(
        [FromServices] IEmployeeReadService employeeReadService,
        CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        // If the caller is a manager, return their direct reports.
        // Also return colleagues (same department, same manager).
        var sameManager = me.ManagerId.HasValue
            ? await employeeReadService.GetByManagerId(me.ManagerId.Value, cancellationToken)
            : new List<EmployeeDto>();

        var myDirectReports = await employeeReadService.GetByManagerId(me.Id, cancellationToken);

        var combined = sameManager.Concat(myDirectReports)
            .DistinctBy(e => e.Id)
            .Where(e => e.Id != me.Id)
            .OrderBy(e => e.FirstName)
            .ToList();

        return Ok(combined);
    }

    [HttpGet("skills")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeSkillDto>>> GetMySkills(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetEmployeeSkillsForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("skills")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<Guid>> AddMySkill(SelfReportSkillBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new SelfReportSkillCommand(me.Id, body.SkillId, body.SkillName, body.Proficiency), cancellationToken));
    }

    [HttpDelete("skills/{employeeSkillId:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> RemoveMySkill(Guid employeeSkillId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RemoveEmployeeSkillCommand(employeeSkillId), cancellationToken);
        return NoContent();
    }

    // Certifications are self-reported (the employee knows what they hold),
    // so this is a real add/delete.
    [HttpGet("certifications")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<CertificationDto>>> GetMyCertifications(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetCertificationsForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("certifications")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<Guid>> AddMyCertification(AddCertificationBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(
            new AddCertificationCommand(me.Id, body.Name, body.IssuingOrganization, body.IssuedOn, body.ExpiresOn), cancellationToken));
    }

    [HttpDelete("certifications/{id:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> DeleteMyCertification(Guid id, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new DeleteCertificationCommand(me.Id, id), cancellationToken);
        return NoContent();
    }

    // Grievances only, never the disciplinary case types (VerbalWarning,
    // WrittenWarning, PerformanceImprovementPlan, Suspension, Other) — GetMyGrievancesQuery
    // (unlike the shared GetEmployeeCasesForEmployeeQuery EmployeesController's
    // admin view uses) filters to Type == Grievance AND RaisedByUserId == the
    // caller, so an employee can raise a concern about themselves but can never
    // self-issue (or see) a disciplinary case someone else filed against them,
    // which stays EmployeeCase.Manage/View-gated on EmployeeCasesController.
    // EmployeeId is always me.Id, same ownership pattern as everything else on
    // this controller — never client-supplied.
    [HttpGet("cases")]
    [RequirePermission("ESS.RaiseCase")]
    public async Task<ActionResult<IReadOnlyList<EmployeeCaseDto>>> GetMyCases(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetMyGrievancesQuery(me.Id), cancellationToken));
    }

    [HttpPost("cases")]
    [RequirePermission("ESS.RaiseCase")]
    public async Task<ActionResult<Guid>> RaiseCase(RaiseCaseRequest body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(
            new CreateEmployeeCaseCommand(me.Id, nameof(EmployeeCaseType.Grievance), body.Description, body.RelatedParty), cancellationToken));
    }

    [HttpGet("surveys")]
    [RequirePermission("ESS.RespondToSurvey")]
    public async Task<ActionResult<IReadOnlyList<SurveyDto>>> GetMyActiveSurveys(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetActiveSurveysForEmployeeQuery(me.Id), cancellationToken));
    }

    [HttpPost("surveys/{id:guid}/respond")]
    [RequirePermission("ESS.RespondToSurvey")]
    public async Task<IActionResult> RespondToSurvey(Guid id, RespondToSurveyBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new SubmitSurveyResponseCommand(id, me.Id, body.Answers, body.Score, body.Comment), cancellationToken);
        return NoContent();
    }

    [HttpGet("reviews")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetMyReviews(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyReviewsQuery(), cancellationToken));

    [HttpPost("reviews/{id:guid}/self-assess")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<IActionResult> SubmitSelfAssessment(Guid id, SelfAssessmentRequest body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new SubmitSelfAssessmentCommand(id, me.Id, body.SelfRating, body.SelfComments), cancellationToken);
        return NoContent();
    }

    [HttpGet("training")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<TrainingEnrollmentDto>>> GetMyTraining(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetMyTrainingEnrollmentsQuery(me.Id), cancellationToken));
    }

    [HttpPost("reviews/{id:guid}/acknowledge")]
    [RequirePermission("Review.Acknowledge")]
    public async Task<IActionResult> AcknowledgeReview(Guid id, AcknowledgeReviewRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AcknowledgeReviewCommand(id, body.EmployeeComments), cancellationToken);
        return NoContent();
    }

    [HttpGet("dependents")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDependentDto>>> GetMyDependents(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetDependentsQuery(me.Id), cancellationToken));
    }

    [HttpPost("dependents")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<Guid>> AddMyDependent(AddMyDependentBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(
            new AddDependentCommand(me.Id, body.Name, body.Relationship, body.DateOfBirth, body.Gender), cancellationToken));
    }

    [HttpPut("dependents/{id:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> UpdateMyDependent(Guid id, AddMyDependentBody body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateDependentCommand(id, body.Name, body.Relationship, body.DateOfBirth, body.Gender), cancellationToken);
        return NoContent();
    }

    [HttpDelete("dependents/{id:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> DeleteMyDependent(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteDependentCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("nominations")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeNominationDto>>> GetMyNominations(CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(new GetNominationsQuery(me.Id), cancellationToken));
    }

    [HttpPost("nominations")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<Guid>> AddMyNomination(AddMyNominationBody body, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        return Ok(await _mediator.Send(
            new AddNominationCommand(me.Id, body.Name, body.Relationship, body.SharePercentage, body.NominationType, body.DateOfBirth), cancellationToken));
    }

    [HttpPut("nominations/{id:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> UpdateMyNomination(Guid id, AddMyNominationBody body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNominationCommand(id, body.Name, body.Relationship, body.SharePercentage, body.NominationType, body.DateOfBirth), cancellationToken);
        return NoContent();
    }

    [HttpDelete("nominations/{id:guid}")]
    [RequirePermission("ESS.View")]
    public async Task<IActionResult> DeleteMyNomination(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteNominationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("tax-declaration-window")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<TaxDeclarationWindowDto?>> GetActiveTaxDeclarationWindow(
        [FromQuery] int financialYearStartYear,
        CancellationToken cancellationToken)
    {
        var window = await _mediator.Send(new GetActiveWindowQuery(financialYearStartYear), cancellationToken);
        return window is null ? NoContent() : Ok(window);
    }

    [HttpGet("tax-proof-submission")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<ActionResult<EmployeeProofSubmissionDto?>> GetMyProofSubmission(
        [FromQuery] int financialYearStartYear,
        CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        var submission = await _proofSubmissionReadService.GetByEmployeeAndYear(me.Id, financialYearStartYear, cancellationToken);
        return submission is null ? NoContent() : Ok(submission);
    }

    [HttpPost("tax-proof-submission/draft")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> SaveMyProofDraft([FromQuery] int financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new SaveProofDraftCommand(me.Id, financialYearStartYear), cancellationToken);
        return NoContent();
    }

    [HttpPost("tax-proof-submission")]
    [RequirePermission("ESS.SubmitTaxDeclaration")]
    [RequireModule("TAX")]
    public async Task<IActionResult> SubmitMyProofs([FromQuery] int financialYearStartYear, CancellationToken cancellationToken)
    {
        var me = await ResolveMe(cancellationToken);
        await _mediator.Send(new SubmitProofsCommand(me.Id, financialYearStartYear), cancellationToken);
        return NoContent();
    }
}

public record RaiseCaseRequest(string Description, string? RelatedParty);

public record CreateGoalRequest(string Title, string? Description, DateOnly? DueDate);

public record UpdateGoalProgressRequest(int ProgressPercent);

public record SelfAssessmentRequest(int SelfRating, string? SelfComments);

public record AcknowledgeReviewRequest(string? EmployeeComments);

public record CheckInRequest(AttendanceSource Source, double? Latitude = null, double? Longitude = null);

public record RequestLeaveBody(string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason);

public record RequestLoanBody(decimal PrincipalAmount, decimal MonthlyEmi, string Purpose);

public record EnrolInInsuranceBody(Guid PlanId);

// Supports both legacy single-question (Score) and multi-question (Answers) surveys.
public record RespondToSurveyBody(
    IReadOnlyList<SurveyAnswerItem>? Answers,
    int? Score,
    string? Comment);

public record SelfReportSkillBody(Guid? SkillId, string? SkillName, string Proficiency);

public record AddCertificationBody(string Name, string? IssuingOrganization, DateOnly IssuedOn, DateOnly? ExpiresOn);

public record AddMyDependentBody(string Name, string Relationship, DateOnly? DateOfBirth, string? Gender);

public record AddMyNominationBody(string Name, string Relationship, decimal SharePercentage, string NominationType, DateOnly? DateOfBirth);

public record SignDocumentBody(string SignatureName);

public record SubmitClaimBody(
    ReimbursementCategory Category, decimal Amount, DateOnly ClaimDate, string Description,
    string? InvoiceNumber = null, DateOnly? BillDate = null);

public class UploadReceiptForm
{
    public IFormFile? File { get; set; }
}

public record UpdateReferenceNumberBody(string? ReferenceNumber);

public class UploadProofDocumentForm
{
    public IFormFile? File { get; set; }
    public string? Category { get; set; }
    public int? FinancialYearStartYear { get; set; }
    public int? Month { get; set; }
    public int? Year { get; set; }
    public string? ReferenceNumber { get; set; }
}

public record RequestSalaryRevisionBody(
    decimal ProposedBasic,
    decimal ProposedHra,
    decimal ProposedSpecialAllowance,
    string EffectiveFrom,
    string Reason);

public record SubmitTaxDeclarationBody(
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal PpfAmount,
    decimal ElssAmount,
    decimal LifeInsurancePremiumAmount,
    decimal HomeLoanPrincipalAmount,
    decimal TuitionFeesAmount,
    decimal OtherSection80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    TaxRegime Regime,
    decimal HomeLoanInterestAmount = 0,
    decimal NpsContributionAmount = 0,
    decimal EducationLoanInterestAmount = 0,
    decimal Donation80GAmount = 0);

// IsProjected: computed from salary structure projection (no runs yet).
// AnnualCtc: nominal full-year package (bonus-free monthly gross × 12).
//   For a mid-year joiner Breakup.GrossSalary < AnnualCtc — the difference
//   shows how many months they were not yet employed this FY.
public record TaxComputationResponse(TaxAnnualBreakupResult Breakup, bool IsProjected, decimal AnnualCtc);

public record SubmitPriorEmployerIncomeBody(int FinancialYearStartYear, string EmployerName, decimal IncomeEarned, decimal TaxDeducted);

public record AmendPriorEmployerIncomeBody(string EmployerName, decimal IncomeEarned, decimal TaxDeducted);

public record UpdateMyPersonalDetailsRequest(
    string? PersonalPhone,
    string? PersonalEmail,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactRelationship,
    string? EmergencyContactPhone);
