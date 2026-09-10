using MediatR;

namespace ERP.BuildingBlocks.Domain;

// Marker for events an aggregate raises about something that already happened
// (past tense) so other modules can react without the raising module knowing or
// calling into them directly. Dispatched in-process via MediatR's INotification
// pipeline after the raising module's own SaveChanges commits — see
// ERP.Infrastructure.Events.DomainEventDispatcher.
public interface IDomainEvent : INotification
{
}
