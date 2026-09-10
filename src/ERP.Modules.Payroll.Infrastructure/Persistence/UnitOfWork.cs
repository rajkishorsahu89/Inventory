using ERP.Infrastructure.Events;
using ERP.Modules.Payroll.Application;
using MediatR;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly PayrollDbContext _db;
    private readonly IMediator _mediator;

    public UnitOfWork(PayrollDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => DomainEventDispatcher.SaveChangesAndDispatchEvents(_db, _mediator, cancellationToken);
}
