using ERP.Modules.Crm.Application;
using ERP.Modules.Crm.Application.Contacts.GetContacts;
using ERP.Modules.Crm.Application.Leads.CreateLead;
using ERP.Modules.Crm.Application.Leads.GetLeads;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.Crm.Domain.Contacts;
using ERP.Modules.Crm.Domain.Leads;
using ERP.Modules.Crm.Domain.Opportunities;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Modules.Crm.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Crm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCrmModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CrmDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();

        services.AddScoped<ILeadReadService, LeadReadService>();
        services.AddScoped<IContactReadService, ContactReadService>();
        services.AddScoped<IOpportunityReadService, OpportunityReadService>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(CreateLeadCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(CreateLeadCommand).Assembly);

        return services;
    }
}
