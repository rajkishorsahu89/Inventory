using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Lop;
using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.CreateLopEntry;

public class CreateLopEntryCommandHandler : IRequestHandler<CreateLopEntryCommand, Guid>
{
    private readonly ILopEntryRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLopEntryCommandHandler(ILopEntryRepository repository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateLopEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = LopEntry.Create(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.Month,
            request.Year,
            request.LopDays,
            request.Reason);

        await _repository.Add(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.Id;
    }
}
