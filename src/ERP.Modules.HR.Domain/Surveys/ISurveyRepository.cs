namespace ERP.Modules.HR.Domain.Surveys;

public interface ISurveyRepository
{
    Task<Survey?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Survey survey, CancellationToken cancellationToken);

    // For SurveyAutoCloseWorker (ERP.Workers) — bypasses the tenant query
    // filter deliberately, same reasoning as
    // IBiometricDeviceRepository.GetAllEnabledDevicesAcrossTenants: a
    // background worker has no per-request tenant to scope to, so it needs
    // to see every tenant's due surveys in one pass before switching into a
    // per-survey WorkerTenantContext scope to actually close each one.
    Task<IReadOnlyList<Survey>> GetAllPublishedPastScheduledCloseAcrossTenants(DateOnly asOfDate, CancellationToken cancellationToken);
}
