using ERP.Modules.Tax.Application;
using ERP.Modules.Tax.Application.PriorEmployerIncomes;
using ERP.Modules.Tax.Application.ProfessionalTaxCalculation;
using ERP.Modules.Tax.Application.ProfessionalTaxSlabs;
using ERP.Modules.Tax.Application.ProofUploadWindows;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Application.TaxProofDocuments;
using ERP.Modules.Tax.Application.TaxSlabs;
using ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using ERP.Modules.Tax.Domain.ProofUploadWindows;
using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure.Persistence;
using ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Tax.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TaxDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<ITaxSlabRepository, TaxSlabRepository>();
        services.AddScoped<ITaxSlabReadService, TaxSlabReadService>();
        services.AddScoped<IEmployeeTaxDeclarationRepository, EmployeeTaxDeclarationRepository>();
        services.AddScoped<IEmployeeTaxDeclarationReadService, EmployeeTaxDeclarationReadService>();
        services.AddScoped<IPriorEmployerIncomeRepository, PriorEmployerIncomeRepository>();
        services.AddScoped<IPriorEmployerIncomeReadService, PriorEmployerIncomeReadService>();
        services.AddScoped<ITaxCalculationService, TaxCalculationService>();
        services.AddScoped<IProfessionalTaxSlabRepository, ProfessionalTaxSlabRepository>();
        services.AddScoped<IProfessionalTaxSlabReadService, ProfessionalTaxSlabReadService>();
        services.AddScoped<IProfessionalTaxCalculationService, ProfessionalTaxCalculationService>();
        services.AddScoped<ITaxDeclarationWindowRepository, TaxDeclarationWindowRepository>();
        services.AddScoped<ITaxDeclarationWindowReadService, TaxDeclarationWindowReadService>();
        services.AddScoped<IProofUploadWindowRepository, ProofUploadWindowRepository>();
        services.AddScoped<IProofUploadWindowReadService, ProofUploadWindowReadService>();
        services.AddScoped<ITaxProofDocumentRepository, TaxProofDocumentRepository>();
        services.AddScoped<ITaxProofDocumentReadService, TaxProofDocumentReadService>();
        services.AddScoped<IEmployeeProofSubmissionRepository, EmployeeProofSubmissionRepository>();
        services.AddScoped<IEmployeeProofSubmissionReadService, EmployeeProofSubmissionReadService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(CreateTaxSlabCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(CreateTaxSlabCommand).Assembly);

        return services;
    }
}
