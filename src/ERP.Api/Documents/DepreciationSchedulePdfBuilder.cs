using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class DepreciationSchedulePdfBuilder
{
    private readonly IAssetService _assets;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public DepreciationSchedulePdfBuilder(IAssetService assets, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _assets = assets;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string AssetCode)?> Build(Guid assetId, CancellationToken ct)
    {
        var asset = await _assets.GetAsset(assetId, ct);
        if (asset is null) return null;

        var depreciations = await _assets.GetDepreciations(assetId, ct);
        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var rows = depreciations
            .Select(d => new DepreciationScheduleRow(d.PeriodYear, d.PeriodMonth, d.Amount, d.ClosingValue, d.Notes, d.RecordedAt))
            .ToList();

        var model = new DepreciationSchedulePdfModel(
            orgName,
            asset.AssetCode,
            asset.Name,
            asset.Category,
            asset.PurchaseDate,
            asset.PurchaseCost,
            asset.CurrentValue,
            asset.DepreciationMethod,
            asset.UsefulLifeYears,
            DateTime.UtcNow,
            rows);

        var pdf = new DepreciationScheduleDocument(model).GeneratePdf();
        return (pdf, asset.AssetCode);
    }
}
