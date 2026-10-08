using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.CannedResponses;
using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.SaveCannedResponse;

public class SaveCannedResponseCommandHandler : IRequestHandler<SaveCannedResponseCommand, CannedResponseDto>
{
    private readonly ICannedResponseRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ERP.BuildingBlocks.MultiTenancy.ITenantContext _tenantContext;

    public SaveCannedResponseCommandHandler(ICannedResponseRepository repo, IUnitOfWork uow,
        ERP.BuildingBlocks.MultiTenancy.ITenantContext tenantContext)
    {
        _repo = repo;
        _uow = uow;
        _tenantContext = tenantContext;
    }

    public async Task<CannedResponseDto> Handle(SaveCannedResponseCommand request, CancellationToken cancellationToken)
    {
        CannedResponse entity;

        if (request.Id.HasValue)
        {
            entity = await _repo.GetByIdAsync(request.Id.Value, cancellationToken)
                ?? throw new DomainException("Canned response not found.");
            entity.Update(request.Title, request.Body, request.Channel);
        }
        else
        {
            entity = CannedResponse.Create(_tenantContext.TenantId, request.Title, request.Body, request.Channel);
            _repo.Add(entity);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return new CannedResponseDto(entity.Id, entity.Title, entity.Body, entity.Channel);
    }
}
