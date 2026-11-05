namespace ERP.Modules.HR.Application.Recruitment.Offers;

public interface IOfferLetterStorage
{
    Task<string> Save(Guid tenantId, Guid offerId, string fileExtension, Stream content, CancellationToken cancellationToken);
    Task<Stream> Open(string storageKey, CancellationToken cancellationToken);
}
