using ERP.Infrastructure.Events;
using ERP.Modules.Projects.Application;
using MediatR;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ProjectsDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(ProjectsDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
