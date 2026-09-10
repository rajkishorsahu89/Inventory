using ERP.Infrastructure.Events;
using ERP.Modules.Crm.Application;
using MediatR;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly CrmDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(CrmDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
