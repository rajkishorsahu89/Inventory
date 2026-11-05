namespace ERP.Modules.HR.Domain.Recruitment;

public interface IOfferRepository
{
    Task<Offer?> GetById(Guid id, CancellationToken cancellationToken);
    Task<Offer?> GetByJobApplicationId(Guid jobApplicationId, CancellationToken cancellationToken);
    Task Add(Offer offer, CancellationToken cancellationToken);
}
