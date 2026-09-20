using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Assets;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.IssueAsset;

public class IssueAssetCommandHandler : IRequestHandler<IssueAssetCommand>
{
    private readonly IAssetRepository _assetRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public IssueAssetCommandHandler(IAssetRepository assetRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _assetRepository = assetRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(IssueAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        asset.Issue(request.EmployeeId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
