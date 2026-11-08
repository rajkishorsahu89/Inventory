using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.Templates;

public class CreateReviewTemplateCommandHandler : IRequestHandler<CreateReviewTemplateCommand, Guid>
{
    private readonly IReviewTemplateRepository _templateRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateReviewTemplateCommandHandler(
        IReviewTemplateRepository templateRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _templateRepository = templateRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateReviewTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = ReviewTemplate.Create(_tenantContext.TenantId, request.Name, request.Questions);
        await _templateRepository.Add(template, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return template.Id;
    }
}
