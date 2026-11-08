using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.Templates;

public class GetReviewTemplatesQueryHandler : IRequestHandler<GetReviewTemplatesQuery, IReadOnlyList<ReviewTemplateDto>>
{
    private readonly IReviewTemplateRepository _templateRepository;

    public GetReviewTemplatesQueryHandler(IReviewTemplateRepository templateRepository)
    {
        _templateRepository = templateRepository;
    }

    public async Task<IReadOnlyList<ReviewTemplateDto>> Handle(GetReviewTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = await _templateRepository.GetAll(cancellationToken);
        return templates
            .Select(t => new ReviewTemplateDto(t.Id, t.Name, t.GetQuestions(), t.CreatedAt))
            .ToList();
    }
}
