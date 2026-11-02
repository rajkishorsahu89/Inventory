using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.Payroll.Application.Payslips.GetPayslip;
using ERP.Platform.Organisations;
using MediatR;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

// Shared by both the ESS self-service download and the admin payslip view —
// composing a PayslipDto (Payroll module) with an EmployeeDto (HR module) and the
// org name (Platform) is exactly the kind of cross-module orchestration that
// belongs at the API layer, not inside any one module.
public class PayslipPdfBuilder
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationComplianceService _complianceService;

    public PayslipPdfBuilder(IMediator mediator, ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory, IOrganisationComplianceService complianceService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _complianceService = complianceService;
    }

    public async Task<byte[]?> Build(Guid employeeId, Guid payrollRunId, CancellationToken cancellationToken)
    {
        var payslip = await _mediator.Send(new GetPayslipQuery(employeeId, payrollRunId), cancellationToken);
        if (payslip is null)
            return null;

        var employee = await _mediator.Send(new GetEmployeeQuery(employeeId), cancellationToken);
        if (employee is null)
            return null;

        var organisationName = await _organisationDirectory.GetName(_tenantContext.TenantId, cancellationToken) ?? "Your Organisation";
        var compliance = await _complianceService.Get(_tenantContext.TenantId, cancellationToken);

        var model = new PayslipPdfModel(
            organisationName,
            compliance?.RegisteredAddress,
            employee.EmployeeCode,
            $"{employee.FirstName} {employee.LastName}",
            employee.DesignationName,
            employee.DepartmentName,
            employee.BranchName,
            employee.Email,
            employee.DateOfBirth,
            employee.DateOfJoining,
            employee.Gender,
            employee.Pan,
            employee.BankAccountNumber,
            payslip.PayPeriodMonth,
            payslip.PayPeriodYear,
            payslip.RunStatus,
            payslip.RunType,
            payslip.RunDate,
            payslip.Basic,
            payslip.Hra,
            payslip.SpecialAllowance,
            payslip.GrossPay,
            payslip.PfEmployeeContribution,
            payslip.PfEmployerContribution,
            payslip.PensionContribution,
            payslip.EsiEmployeeDeduction,
            payslip.EsiEmployerContribution,
            payslip.TaxDeducted,
            payslip.ProfessionalTaxDeducted,
            payslip.LoanDeduction,
            payslip.ReimbursementAmount,
            payslip.BonusAmount,
            payslip.GratuityAmount,
            payslip.LeaveEncashmentAmount,
            payslip.LopDays,
            payslip.LopDeduction,
            payslip.NetPay);

        return new PayslipDocument(model).GeneratePdf();
    }
}
