using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.Templates;

public record CreateReviewTemplateCommand(string Name, IReadOnlyList<string> Questions) : IRequest<Guid>;
