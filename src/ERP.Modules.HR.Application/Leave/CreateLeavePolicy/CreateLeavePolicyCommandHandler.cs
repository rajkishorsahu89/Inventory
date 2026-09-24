using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.CreateLeavePolicy;

public class CreateLeavePolicyCommandHandler : IRequestHandler<CreateLeavePolicyCommand, Guid>
{
    private readonly ILeavePolicyRepository _leavePolicyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLeavePolicyCommandHandler(ILeavePolicyRepository leavePolicyRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _leavePolicyRepository = leavePolicyRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateLeavePolicyCommand request, CancellationToken cancellationToken)
    {
        if (await _leavePolicyRepository.GetByCode(request.Code, cancellationToken) is not null)
            throw new DomainException($"A leave type with the code \"{request.Code}\" already exists.");

        // First customization for this tenant: materialize the built-in defaults as
        // real rows first (skipping the one about to be created below), so adding
        // "Maternity" doesn't silently make Sick/Earned disappear — see
        // LeavePolicyReadService.GetAll's "any configured row means defaults no
        // longer apply at all" fallback.
        var existing = await _leavePolicyRepository.GetAll(cancellationToken);
        if (existing.Count == 0)
        {
            foreach (var (code, name, annualDays) in DefaultLeavePolicies.Seed)
            {
                if (code == request.Code) continue;
                await _leavePolicyRepository.Add(LeavePolicy.Create(_tenantContext.TenantId, code, name, annualDays), cancellationToken);
            }
        }

        var policy = LeavePolicy.Create(_tenantContext.TenantId, request.Code, request.Name, request.AnnualDays, request.CarryForwardLimit);
        await _leavePolicyRepository.Add(policy, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return policy.Id;
    }
}
