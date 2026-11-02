using ERP.Modules.Payroll.Application;
using ERP.Modules.Payroll.Application.Bonuses;
using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Lop;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;
using ERP.Modules.Payroll.Application.Payslips;
using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Application.SalaryRevisions;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Domain.Bonuses;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.Lop;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Domain.Reimbursements;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using ERP.Modules.Payroll.Infrastructure.Persistence;
using ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;
using ERP.Modules.Payroll.Infrastructure.Reimbursements;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Payroll.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPayrollModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PayrollDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<ISalaryStructureRepository, SalaryStructureRepository>();
        services.AddScoped<ISalaryStructureReadService, SalaryStructureReadService>();
        services.AddScoped<ISalaryRevisionRequestRepository, SalaryRevisionRequestRepository>();
        services.AddScoped<ISalaryRevisionRequestReadService, SalaryRevisionRequestReadService>();
        services.AddScoped<IPayrollRunRepository, PayrollRunRepository>();
        services.AddScoped<IPayrollRunReadService, PayrollRunReadService>();
        services.AddScoped<IPayslipReadService, PayslipReadService>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<ILoanReadService, LoanReadService>();
        services.AddScoped<IReimbursementClaimRepository, ReimbursementClaimRepository>();
        services.AddScoped<IReimbursementClaimReadService, ReimbursementClaimReadService>();
        services.AddScoped<IReimbursementReceiptRepository, ReimbursementReceiptRepository>();
        services.AddScoped<IReimbursementReceiptStorage, LocalReimbursementReceiptStorage>();
        services.AddScoped<IReimbursementPolicyRepository, ReimbursementPolicyRepository>();
        services.AddScoped<IReimbursementPolicyReadService, ReimbursementPolicyReadService>();
        services.AddScoped<IBonusRepository, BonusRepository>();
        services.AddScoped<IBonusReadService, BonusReadService>();
        services.AddScoped<ILopEntryRepository, LopEntryRepository>();
        services.AddScoped<ILopEntryReadService, LopEntryReadService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(RunPayrollCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(RunPayrollCommand).Assembly);

        return services;
    }
}
