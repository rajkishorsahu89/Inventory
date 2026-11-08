namespace ERP.Modules.HR.Application.Performance.Reviews.Templates;

public record ReviewTemplateDto(Guid Id, string Name, IReadOnlyList<string> Questions, DateTimeOffset CreatedAt);
