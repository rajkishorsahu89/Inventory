using ERP.Infrastructure.Events;
using ERP.Modules.Benefits.Application;
using MediatR;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly BenefitsDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(BenefitsDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
