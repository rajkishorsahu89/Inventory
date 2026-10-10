namespace ERP.Modules.Crm.Application.Conversations;

public interface IWhatsAppMediaService
{
    Task<(string LocalUrl, string AttachmentType)?> DownloadAndSaveAsync(
        string mediaId, string accessToken, CancellationToken ct);
}
