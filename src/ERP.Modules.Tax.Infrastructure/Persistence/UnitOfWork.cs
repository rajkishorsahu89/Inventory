using ERP.Infrastructure.Events;
using ERP.Modules.Tax.Application;
using MediatR;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly TaxDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(TaxDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
