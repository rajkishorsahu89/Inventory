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
    public DateTime? LastInboundAt { get; private set; }
    public int UnreadCount { get; private set; }

    public Guid? AssignedAgentId { get; private set; }
    public string? AssignedAgentName { get; private set; }

    public int? CsatScore { get; private set; }
    public DateTime? SnoozeUntil { get; private set; }

    private readonly List<ConversationMessage> _messages = new();
    public IReadOnlyList<ConversationMessage> Messages => _messages;

    private readonly List<ConversationLabel> _labels = new();
    public IReadOnlyList<ConversationLabel> Labels => _labels;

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

    public ConversationMessage AddInbound(string body, string senderName, string? attachmentUrl = null, string? attachmentType = null)
    {
        if (string.IsNullOrWhiteSpace(body) && string.IsNullOrWhiteSpace(attachmentUrl))
            throw new DomainException("Message must have a body or an attachment.");

        var msg = ConversationMessage.Create(TenantId, Id, MessageDirection.Inbound, body, senderName, attachmentUrl, attachmentType);
        _messages.Add(msg);
        LastMessageAt = msg.SentAt;
        LastInboundAt = msg.SentAt;
        UnreadCount++;
        if (Status == ConversationStatus.Closed)
            Status = ConversationStatus.Open;
        SnoozeUntil = null; // inbound reply wakes any snooze
        return msg;
    }

    public ConversationMessage AddOutbound(string body, string agentName, string? attachmentUrl = null, string? attachmentType = null)
    {
        if (string.IsNullOrWhiteSpace(body) && string.IsNullOrWhiteSpace(attachmentUrl))
            throw new DomainException("Message must have a body or an attachment.");

        var msg = ConversationMessage.Create(TenantId, Id, MessageDirection.Outbound, body, agentName, attachmentUrl, attachmentType);
        _messages.Add(msg);
        LastMessageAt = msg.SentAt;
        return msg;
    }

    public ConversationMessage AddNote(string body, string agentName)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Note body is required.");

        var msg = ConversationMessage.Create(TenantId, Id, MessageDirection.Outbound, body, agentName, isNote: true);
        _messages.Add(msg);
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

    public void AddLabel(ConversationLabel label)
    {
        if (!_labels.Any(l => l.Id == label.Id))
            _labels.Add(label);
    }

    public void RemoveLabel(Guid labelId)
    {
        var label = _labels.FirstOrDefault(l => l.Id == labelId);
        if (label is not null) _labels.Remove(label);
    }

    public void RecordCsat(int score)
    {
        if (score < 1 || score > 5) throw new DomainException("CSAT score must be between 1 and 5.");
        CsatScore = score;
    }

    public void Snooze(DateTime until)
    {
        if (Status == ConversationStatus.Closed)
            throw new DomainException("Cannot snooze a closed conversation.");
        SnoozeUntil = until.Kind == DateTimeKind.Utc ? until : until.ToUniversalTime();
    }

    public void Unsnooze() => SnoozeUntil = null;
}
