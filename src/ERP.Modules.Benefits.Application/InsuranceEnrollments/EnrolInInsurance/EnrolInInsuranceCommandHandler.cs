using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.EnrolInInsurance;

public class EnrolInInsuranceCommandHandler : IRequestHandler<EnrolInInsuranceCommand, Guid>
{
    private readonly IInsurancePlanRepository _planRepository;
    private readonly IInsuranceEnrollmentRepository _enrollmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EnrolInInsuranceCommandHandler(
        IInsurancePlanRepository planRepository, IInsuranceEnrollmentRepository enrollmentRepository,
        ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _enrollmentRepository = enrollmentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(EnrolInInsuranceCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planRepository.GetById(request.PlanId, cancellationToken)
            ?? throw new DomainException("Plan not found.");
        if (!plan.IsActive)
            throw new DomainException("This plan is no longer accepting enrollments.");

        if (await _enrollmentRepository.HasActiveEnrollment(request.EmployeeId, request.PlanId, cancellationToken))
            throw new DomainException("You are already enrolled in this plan.");

        var enrollment = InsuranceEnrollment.Enrol(_tenantContext.TenantId, request.EmployeeId, request.PlanId);

        await _enrollmentRepository.Add(enrollment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return enrollment.Id;
    }
}
