using ERP.Modules.Tax.Application.TaxCalculation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Tax.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxModule(this IServiceCollection services)
    {
        services.AddScoped<ITaxCalculationService, SimplifiedTaxCalculationService>();
        return services;
    }
}
