using ERP.BuildingBlocks.Domain;
using ERP.Modules.Assets.Application;
using ERP.Modules.HR.Domain.Assets;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Assets.IssueAsset;

public class IssueAssetCommandHandler : IRequestHandler<IssueAssetCommand>
{
    private readonly IAssetRepository _assetRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAssetService _fixedAssetService;

    public IssueAssetCommandHandler(IAssetRepository assetRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork, IAssetService fixedAssetService)
    {
        _assetRepository = assetRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _fixedAssetService = fixedAssetService;
    }

    public async Task Handle(IssueAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetById(request.AssetId, cancellationToken)
            ?? throw new DomainException("Asset not found.");

        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        asset.Issue(request.EmployeeId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _fixedAssetService.SyncAssignment(
            asset.AssetTag, $"{employee.FirstName} {employee.LastName}", cancellationToken);
    }
}
