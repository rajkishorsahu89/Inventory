using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.PfProfiles;
using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.EnrolInPf;

public class EnrolInPfCommandHandler : IRequestHandler<EnrolInPfCommand, Guid>
{
    private readonly IEmployeePfProfileRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EnrolInPfCommandHandler(
        IEmployeePfProfileRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(EnrolInPfCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.GetActiveByEmployeeId(request.EmployeeId, cancellationToken) is not null)
            throw new DomainException("This employee is already enrolled in PF. Opt them out first to re-enrol.");

        var profile = EmployeePfProfile.Enrol(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.Uan,
            request.PensionApplicable,
            request.VoluntaryPfPercentage,
            request.EffectiveFrom);

        await _repository.Add(profile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return profile.Id;
    }
}
