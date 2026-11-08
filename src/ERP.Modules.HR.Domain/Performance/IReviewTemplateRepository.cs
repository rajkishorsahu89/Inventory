namespace ERP.Modules.HR.Domain.Performance;

public interface IReviewTemplateRepository
{
    Task Add(ReviewTemplate template, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewTemplate>> GetAll(CancellationToken cancellationToken);
}
