using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetInboxAnalytics;

public record GetInboxAnalyticsQuery(int Days = 30) : IRequest<InboxAnalyticsDto>;
