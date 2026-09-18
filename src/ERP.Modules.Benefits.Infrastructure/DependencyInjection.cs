using ERP.Modules.Benefits.Application;
using ERP.Modules.Benefits.Application.EsiCalculation;
using ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;
using ERP.Modules.Benefits.Application.GratuityCalculation;
using ERP.Modules.Benefits.Application.InsuranceEnrollments;
using ERP.Modules.Benefits.Application.InsurancePlans;
using ERP.Modules.Benefits.Application.PfCalculation;
using ERP.Modules.Benefits.Application.PfProfiles.EnrolInPf;
using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using ERP.Modules.Benefits.Domain.PfProfiles;
using ERP.Modules.Benefits.Infrastructure.Persistence;
using ERP.Modules.Benefits.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Benefits.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBenefitsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BenefitsDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<IEmployeePfProfileRepository, EmployeePfProfileRepository>();
        services.AddScoped<IPfProfileReadService, PfProfileReadService>();
        services.AddScoped<IPfCalculationService, PfCalculationService>();
        services.AddScoped<IEmployeeEsiProfileRepository, EmployeeEsiProfileRepository>();
        services.AddScoped<IEsiProfileReadService, EsiProfileReadService>();
        services.AddScoped<IEsiCalculationService, EsiCalculationService>();
        services.AddScoped<IGratuityCalculationService, GratuityCalculationService>();
        services.AddScoped<IInsurancePlanRepository, InsurancePlanRepository>();
        services.AddScoped<IPlanReadService, PlanReadService>();
        services.AddScoped<IInsuranceEnrollmentRepository, InsuranceEnrollmentRepository>();
        services.AddScoped<IEnrollmentReadService, EnrollmentReadService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(EnrolInPfCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(EnrolInPfCommand).Assembly);

        return services;
    }
}
