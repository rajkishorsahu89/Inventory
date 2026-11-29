using ERP.Modules.Purchasing.Application;
using ERP.Modules.Purchasing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Purchasing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchasingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PurchasingDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });
        services.AddScoped<ISupplierInvoiceAttachmentStorage, LocalSupplierInvoiceAttachmentStorage>();
        services.AddScoped<ISupplierDocumentStorage, LocalSupplierDocumentStorage>();
        services.AddScoped<IPurchasingService, PurchasingService>();
        return services;
    }
}
