using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Surveys;

public class SurveyQuestion : Entity
{
    public Guid SurveyId { get; private set; }
    public string Text { get; private set; } = null!;
    public int Order { get; private set; }

    private SurveyQuestion()
    {
        // EF Core
    }

    public static SurveyQuestion Create(Guid tenantId, Guid surveyId, string text, int order)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Question text is required.");

        return new SurveyQuestion
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SurveyId = surveyId,
            Text = text.Trim(),
            Order = order
        };
    }
}
