using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.AiCalls;
using ERP.Modules.Crm.Domain.AudienceSegments;
using ERP.Modules.Crm.Domain.Automation;
using ERP.Modules.Crm.Domain.Broadcast;
using ERP.Modules.Crm.Domain.CannedResponses;
using ERP.Modules.Crm.Domain.Contacts;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.EmailSequences;
using ERP.Modules.Crm.Domain.InboxSettings;
using ERP.Modules.Crm.Domain.Leads;
using ERP.Modules.Crm.Domain.Opportunities;
using ERP.Modules.Crm.Domain.Pipeline;
using ERP.Modules.Crm.Domain.SalesGoals;
using ERP.Modules.Crm.Domain.Marketing;
using ERP.Modules.Crm.Domain.SocialPages;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class CrmDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public CrmDbContext(DbContextOptions<CrmDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<CrmActivity> Activities => Set<CrmActivity>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
    public DbSet<ConversationLabel> ConversationLabels => Set<ConversationLabel>();
    public DbSet<InboxChannelSetting> InboxChannelSettings => Set<InboxChannelSetting>();
    public DbSet<CannedResponse> CannedResponses => Set<CannedResponse>();
    public DbSet<WhatsAppMessageTemplate> WhatsAppMessageTemplates => Set<WhatsAppMessageTemplate>();
    public DbSet<AssignmentRule> AssignmentRules => Set<AssignmentRule>();
    public DbSet<SalesGoal> SalesGoals => Set<SalesGoal>();
    public DbSet<EmailSequence> EmailSequences => Set<EmailSequence>();
    public DbSet<EmailSequenceStep> EmailSequenceSteps => Set<EmailSequenceStep>();
    public DbSet<SequenceEnrollment> SequenceEnrollments => Set<SequenceEnrollment>();
    public DbSet<AutomationFlow> AutomationFlows => Set<AutomationFlow>();
    public DbSet<AutomationStep> AutomationSteps => Set<AutomationStep>();
    public DbSet<PendingAutomationStep> PendingAutomationSteps => Set<PendingAutomationStep>();
    public DbSet<AutomationFlowTriggerLog> AutomationFlowTriggerLogs => Set<AutomationFlowTriggerLog>();
    public DbSet<AiCallAgent> AiCallAgents => Set<AiCallAgent>();
    public DbSet<AiCallLog> AiCallLogs => Set<AiCallLog>();
    public DbSet<BroadcastCampaign> BroadcastCampaigns => Set<BroadcastCampaign>();
    public DbSet<BroadcastRecipient> BroadcastRecipients => Set<BroadcastRecipient>();
    public DbSet<BroadcastAutomation> BroadcastAutomations => Set<BroadcastAutomation>();
    public DbSet<StageExitCriteria> StageExitCriteria => Set<StageExitCriteria>();
    public DbSet<AudienceSegment> AudienceSegments => Set<AudienceSegment>();
    public DbSet<AudienceSegmentMember> AudienceSegmentMembers => Set<AudienceSegmentMember>();
    public DbSet<SocialPageConnection> SocialPageConnections => Set<SocialPageConnection>();
    public DbSet<MarketingAbTest> MarketingAbTests => Set<MarketingAbTest>();
    public DbSet<MarketingAbTestVariant> MarketingAbTestVariants => Set<MarketingAbTestVariant>();
    public DbSet<MarketingTrackedLink> MarketingTrackedLinks => Set<MarketingTrackedLink>();
    public DbSet<MarketingCampaignRoi> MarketingCampaignRois => Set<MarketingCampaignRoi>();
    public DbSet<MarketingContactImportBatch> MarketingContactImportBatches => Set<MarketingContactImportBatch>();
    public DbSet<MarketingContactConsent> MarketingContactConsents => Set<MarketingContactConsent>();
    public DbSet<MarketingOptInForm> MarketingOptInForms => Set<MarketingOptInForm>();
    public DbSet<MarketingQrCode> MarketingQrCodes => Set<MarketingQrCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("crm"); // §4 — own schema, distinct from other modules
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);

        modelBuilder.Entity<Lead>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Contact>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Opportunity>().HasQueryFilter(o => o.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<CrmActivity>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Conversation>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ConversationMessage>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ConversationLabel>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<InboxChannelSetting>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<CannedResponse>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<WhatsAppMessageTemplate>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AssignmentRule>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SalesGoal>().HasQueryFilter(g => g.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmailSequence>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SequenceEnrollment>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AutomationFlow>().HasQueryFilter(f => f.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AutomationStep>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<PendingAutomationStep>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AutomationFlowTriggerLog>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AiCallAgent>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AiCallLog>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<BroadcastCampaign>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<BroadcastRecipient>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<BroadcastAutomation>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<StageExitCriteria>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AudienceSegment>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AudienceSegmentMember>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SocialPageConnection>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingAbTest>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingAbTestVariant>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingTrackedLink>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingCampaignRoi>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingContactImportBatch>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingContactConsent>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingOptInForm>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<MarketingQrCode>().HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
    }
}
