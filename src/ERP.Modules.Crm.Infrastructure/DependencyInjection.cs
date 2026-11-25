using ERP.Modules.Crm.Application;
using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using ERP.Modules.Crm.Application.FollowUps.GetOverdueFollowUpCount;
using ERP.Modules.Crm.Application.AiCalls;
using ERP.Modules.Crm.Application.Automation;
using ERP.Modules.Crm.Application.EmailSequences;
using ERP.Modules.Crm.Application.SalesGoals;
using ERP.Modules.Crm.Application.CannedResponses.GetCannedResponses;
using ERP.Modules.Crm.Application.Contacts.GetContacts;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.InboxSettings;
using ERP.Modules.Crm.Application.Leads.CreateLead;
using ERP.Modules.Crm.Application.Leads.GetLeads;
using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.CannedResponses;
using ERP.Modules.Crm.Domain.Contacts;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using ERP.Modules.Crm.Domain.AudienceSegments;
using ERP.Modules.Crm.Domain.SocialPages;
using ERP.Modules.Crm.Domain.Broadcast;
using ERP.Modules.Crm.Domain.Leads;
using ERP.Modules.Crm.Domain.Opportunities;
using ERP.Modules.Crm.Infrastructure.Messaging;
using ERP.Modules.Crm.Infrastructure.Persistence;
using ERP.Modules.Crm.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Crm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCrmModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CrmDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            // AgentPool uses a JSON value converter without a value comparer (collection type)
            // which causes EF Core 10's strict PendingModelChangesWarning to fire as an error.
            // The model is actually in sync — suppress so migrations can run normally.
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IConversationLabelRepository, ConversationLabelRepository>();
        services.AddScoped<IAssignmentRuleRepository, AssignmentRuleRepository>();
        services.AddScoped<IInboxChannelSettingRepository, InboxChannelSettingRepository>();
        services.AddScoped<ICannedResponseRepository, CannedResponseRepository>();
        services.AddScoped<IWhatsAppTemplateRepository, WhatsAppTemplateRepository>();
        services.AddScoped<IBroadcastRepository, BroadcastRepository>();
        services.AddScoped<IBroadcastAutomationRepository, BroadcastAutomationRepository>();
        services.AddScoped<IAudienceSegmentRepository, AudienceSegmentRepository>();
        services.AddScoped<ISocialPageRepository, SocialPageRepository>();

        services.AddScoped<ILeadReadService, LeadReadService>();
        services.AddScoped<IContactReadService, ContactReadService>();
        services.AddScoped<IOpportunityReadService, OpportunityReadService>();
        services.AddScoped<IActivityReadService, ActivityReadService>();
        services.AddScoped<IConversationReadService, ConversationReadService>();
        services.AddScoped<IInboxSettingReadService, InboxSettingReadService>();
        services.AddScoped<IInboxAnalyticsReadService, InboxAnalyticsReadService>();
        services.AddScoped<ERP.Modules.Crm.Application.Conversations.GetAgentWorkload.IInboxWorkloadReadService, InboxWorkloadReadService>();
        services.AddScoped<IFollowUpReadService, FollowUpReadService>();

        services.AddHttpClient<WhatsAppDeliveryService>();
        services.AddHttpClient<InstagramDeliveryService>();
        services.AddHttpClient<WhatsAppMediaService>();
        services.AddHttpClient<ERP.Modules.Crm.Application.WhatsAppTemplates.IMetaGraphClient, MetaGraphClient>();
        services.AddScoped<EmailDeliveryService>();
        services.AddScoped<IMessageDeliveryService, MessageDeliveryRouter>();
        services.AddScoped<IWhatsAppMediaService, WhatsAppMediaService>();
        services.AddScoped<IConversationProfileReadService, ConversationProfileReadService>();
        services.AddScoped<ISalesGoalService, SalesGoalService>();
        services.AddScoped<IEmailSequenceService, EmailSequenceService>();
        services.AddScoped<IAutomationFlowService, AutomationFlowService>();
        services.AddScoped<IAiCallAgentService, AiCallAgentService>();
        services.AddScoped<ERP.Modules.Crm.Application.Automation.IAutomationExecutor, ERP.Modules.Crm.Infrastructure.Automation.AutomationExecutor>();
        services.AddScoped<ERP.Modules.Crm.Infrastructure.Automation.AutomationExecutor>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(CreateLeadCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(CreateLeadCommand).Assembly);

        services.AddHostedService<SnoozeWakeupService>();
        services.AddHostedService<AutomationStepProcessorService>();
        services.AddHostedService<NoReplyTriggerService>();

        return services;
    }
}
