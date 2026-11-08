using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.Templates;

public record GetReviewTemplatesQuery : IRequest<IReadOnlyList<ReviewTemplateDto>>;
