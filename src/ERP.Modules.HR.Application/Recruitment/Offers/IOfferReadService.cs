namespace ERP.Modules.HR.Application.Recruitment.Offers;

public interface IOfferReadService
{
    Task<OfferDto?> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken);
}
