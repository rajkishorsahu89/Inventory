using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.EsiProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.EnrolInEsi;

public class EnrolInEsiCommandHandler : IRequestHandler<EnrolInEsiCommand, Guid>
{
    private readonly IEmployeeEsiProfileRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EnrolInEsiCommandHandler(
        IEmployeeEsiProfileRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(EnrolInEsiCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken) is not null)
            throw new DomainException("This employee is already enrolled in ESI. Opt them out first to re-enrol.");

        var profile = EmployeeEsiProfile.Enrol(_tenantContext.TenantId, request.EmployeeId, request.EsiNumber, request.EffectiveFrom);

        await _repository.Add(profile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return profile.Id;
    }
}
