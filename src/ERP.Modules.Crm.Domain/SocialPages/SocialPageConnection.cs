using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.SocialPages;

public class SocialPageConnection : Entity
{
    public SocialNetwork SocialNetwork { get; private set; }
    public string PageId { get; private set; } = "";
    public string PageName { get; private set; } = "";
    public string PageAccessToken { get; private set; } = "";
    // For Instagram: the IG Business Account ID linked to the FB page
    public string? InstagramAccountId { get; private set; }
    public DateTime ConnectedAt { get; private set; }

    private SocialPageConnection() { }

    public static SocialPageConnection Connect(
        Guid tenantId, SocialNetwork network, string pageId, string pageName,
        string pageAccessToken, string? instagramAccountId = null)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SocialNetwork = network,
            PageId = pageId.Trim(),
            PageName = pageName.Trim(),
            PageAccessToken = pageAccessToken.Trim(),
            InstagramAccountId = instagramAccountId?.Trim(),
            ConnectedAt = DateTime.UtcNow,
        };

    public void UpdateToken(string pageAccessToken) =>
        PageAccessToken = pageAccessToken.Trim();

    public void Rename(string pageName) =>
        PageName = pageName.Trim();
}
