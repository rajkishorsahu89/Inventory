using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Conversations;

public class Conversation : Entity
{
    public Channel Channel { get; private set; }
    public ConversationStatus Status { get; private set; }

    // The external identity for this contact on the channel — e.g. a WhatsApp
    // phone number, an email address, or an Instagram user ID. Used to match
    // inbound webhook payloads back to the right conversation.
    public string ExternalId { get; private set; } = null!;

    // Display name sourced from the channel or overridden by the agent.
    public string ContactName { get; private set; } = null!;

    // Optional links back to CRM entities.
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime LastMessageAt { get; private set; }
    public int UnreadCount { get; private set; }

    public Guid? AssignedAgentId { get; private set; }
    public string? AssignedAgentName { get; private set; }

    private readonly List<ConversationMessage> _messages = new();
    public IReadOnlyList<ConversationMessage> Messages => _messages;

    private Conversation() { }

    public static Conversation Open(
        Guid tenantId, Channel channel, string externalId, string contactName,
        Guid? leadId = null, Guid? contactId = null)
    {
        if (string.IsNullOrWhiteSpace(externalId))
            throw new DomainException("ExternalId is required.");
        if (string.IsNullOrWhiteSpace(contactName))
            throw new DomainException("ContactName is required.");

        return new Conversation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Channel = channel,
            Status = ConversationStatus.Open,
            ExternalId = externalId.Trim(),
            ContactName = contactName.Trim(),
            LeadId = leadId,
            ContactId = contactId,
            CreatedAt = DateTime.UtcNow,
            LastMessageAt = DateTime.UtcNow,
            UnreadCount = 0,
        };
    }

    public ConversationMessage AddInbound(string body, string senderName)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Message body is required.");

        var msg = ConversationMessage.Create(TenantId, Id, MessageDirection.Inbound, body, senderName);
        _messages.Add(msg);
        LastMessageAt = msg.SentAt;
        UnreadCount++;
        if (Status == ConversationStatus.Closed)
            Status = ConversationStatus.Open;
        return msg;
    }

    public ConversationMessage AddOutbound(string body, string agentName)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Message body is required.");

        var msg = ConversationMessage.Create(TenantId, Id, MessageDirection.Outbound, body, agentName);
        _messages.Add(msg);
        LastMessageAt = msg.SentAt;
        return msg;
    }

    public void MarkRead() => UnreadCount = 0;

    public void Close()
    {
        if (Status == ConversationStatus.Closed)
            throw new DomainException("Conversation is already closed.");
        Status = ConversationStatus.Closed;
    }

    public void Reopen() => Status = ConversationStatus.Open;

    public void Assign(Guid agentId, string agentName)
    {
        AssignedAgentId = agentId;
        AssignedAgentName = agentName;
    }

    public void Unassign()
    {
        AssignedAgentId = null;
        AssignedAgentName = null;
    }

    public void LinkLead(Guid leadId) => LeadId = leadId;
    public void LinkContact(Guid contactId) => ContactId = contactId;
}
