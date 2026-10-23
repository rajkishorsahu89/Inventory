using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class AssetRegisterPdfBuilder
{
    private readonly IAssetService _assets;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public AssetRegisterPdfBuilder(IAssetService assets, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _assets = assets;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<byte[]> Build(CancellationToken ct)
    {
        var assets = await _assets.GetAssets(ct);
        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var rows = assets
            .OrderBy(a => a.AssetCode)
            .Select(a =>
            {
                var depPct = a.PurchaseCost > 0
                    ? (int)Math.Min(100, Math.Round((a.PurchaseCost - a.CurrentValue) / a.PurchaseCost * 100))
                    : 0;
                return new AssetRegisterRow(
                    a.AssetCode,
                    a.Name,
                    a.Category,
                    a.PurchaseDate,
                    a.PurchaseCost,
                    a.CurrentValue,
                    depPct,
                    a.Status);
            })
            .ToList();

        var model = new AssetRegisterPdfModel(orgName, DateTime.UtcNow, rows);
        return new AssetRegisterDocument(model).GeneratePdf();
    }
}
