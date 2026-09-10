using ERP.BuildingBlocks.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Events;

// Shared by every module's own UnitOfWork (each module keeps its own IUnitOfWork
// type rather than a shared one — see e.g. ERP.Modules.HR.Application.IUnitOfWork
// for why) so "raise an event on an aggregate, it gets published once the change is
// committed" works the same way everywhere. Events are collected before SaveChanges
// and published after it succeeds, so a handler in another module never sees an
// event for a change that didn't actually commit.
public static class DomainEventDispatcher
{
    public static async Task<int> SaveChangesAndDispatchEvents(DbContext db, IMediator mediator, CancellationToken cancellationToken)
    {
        var entitiesWithEvents = db.ChangeTracker.Entries<Entity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        var result = await db.SaveChangesAsync(cancellationToken);

        var events = entitiesWithEvents.SelectMany(e => e.DomainEvents).ToList();
        foreach (var entity in entitiesWithEvents)
            entity.ClearDomainEvents();

        foreach (var domainEvent in events)
            await mediator.Publish(domainEvent, cancellationToken);

        return result;
    }
}
