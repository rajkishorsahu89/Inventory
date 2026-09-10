using ERP.Infrastructure.Events;
using ERP.Modules.HR.Application;
using MediatR;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly HrDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(HrDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
