using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.Payroll.Application.Payslips.GetPayslip;
using ERP.Modules.Payroll.Application.Payslips.GetPayslipsForFinancialYear;
using ERP.Modules.Tax.Application.TaxDeclarations.GetDeclarationForEmployee;
using ERP.Platform.Organisations;
using MediatR;
using QuestPDF.Fluent;
using System.Net.Http;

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
    private readonly IOrganisationProfileService _organisationProfileService;
    private readonly IHttpClientFactory _httpClientFactory;

    public PayslipPdfBuilder(IMediator mediator, ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory, IOrganisationComplianceService complianceService,
        IOrganisationProfileService organisationProfileService, IHttpClientFactory httpClientFactory)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _complianceService = complianceService;
        _organisationProfileService = organisationProfileService;
        _httpClientFactory = httpClientFactory;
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

        byte[]? logoBytes = null;
        var profile = await _organisationProfileService.Get(_tenantContext.TenantId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(profile?.LogoUrl))
        {
            try
            {
                using var http = _httpClientFactory.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(5);
                logoBytes = await http.GetByteArrayAsync(profile.LogoUrl, cancellationToken);
            }
            catch { /* logo fetch failure must never break PDF generation */ }
        }

        var fyStartYear = FinancialYear.StartYearFor(payslip.PayPeriodMonth, payslip.PayPeriodYear);
        var declaration = await _mediator.Send(new GetDeclarationForEmployeeQuery(employeeId, fyStartYear), cancellationToken);
        var taxRegime = declaration?.Regime == "Old" ? "Old Regime" : "New Regime";

        var fyPayslips = await _mediator.Send(new GetPayslipsForFinancialYearQuery(employeeId, fyStartYear), cancellationToken);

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
            payslip.NetPay,
            taxRegime,
            payslip.LtaAllowance,
            payslip.MobileAllowance,
            payslip.PetrolAllowance,
            payslip.DriverAllowance,
            payslip.ProfessionalImprovementAllowance,
            payslip.InternetAllowance,
            payslip.MealAllowance,
            fyPayslips.Sum(p => p.Basic),
            fyPayslips.Sum(p => p.Hra),
            fyPayslips.Sum(p => p.SpecialAllowance),
            fyPayslips.Sum(p => p.LtaAllowance),
            fyPayslips.Sum(p => p.MobileAllowance),
            fyPayslips.Sum(p => p.PetrolAllowance),
            fyPayslips.Sum(p => p.DriverAllowance),
            fyPayslips.Sum(p => p.ProfessionalImprovementAllowance),
            fyPayslips.Sum(p => p.InternetAllowance),
            fyPayslips.Sum(p => p.MealAllowance),
            fyPayslips.Sum(p => p.GrossPay),
            fyPayslips.Sum(p => p.BonusAmount),
            fyPayslips.Sum(p => p.ReimbursementAmount),
            fyPayslips.Sum(p => p.GratuityAmount),
            fyPayslips.Sum(p => p.LeaveEncashmentAmount),
            fyPayslips.Sum(p => p.PfEmployeeContribution),
            fyPayslips.Sum(p => p.ProfessionalTaxDeducted),
            fyPayslips.Sum(p => p.EsiEmployeeDeduction),
            fyPayslips.Sum(p => p.TaxDeducted),
            fyPayslips.Sum(p => p.LoanDeduction),
            fyPayslips.Sum(p => p.LopDeduction),
            fyPayslips.Sum(p => p.NetPay),
            LogoBytes: logoBytes);

        return new PayslipDocument(model).GeneratePdf();
    }
}
