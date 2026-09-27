using ERP.Modules.HR.Application;
using ERP.Modules.HR.Domain.Surveys;

namespace ERP.Workers;

// Same two-phase shape as DeadDeviceAlertWorker: one scope builds a cross-tenant
// worklist of surveys past their ScheduledCloseDate, then a fresh scope per
// survey (WorkerTenantContext set to that survey's own TenantId) runs the normal
// tenant-scoped ISurveyRepository/IUnitOfWork exactly as if this were a regular
// per-request Close() call. A survey without a ScheduledCloseDate is never
// touched here — only the manual "Close" admin action applies to it.
public class SurveyAutoCloseWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SurveyAutoCloseWorker> _logger;
    private readonly TimeSpan _interval;

    public SurveyAutoCloseWorker(IServiceScopeFactory scopeFactory, ILogger<SurveyAutoCloseWorker> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var minutes = configuration.GetValue<int?>("SurveyAutoCloseWorker:IntervalMinutes") ?? 60;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "SurveyAutoCloseWorker run failed; will retry next interval.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        List<(Guid SurveyId, Guid TenantId)> due;

        using (var listScope = _scopeFactory.CreateScope())
        {
            var surveyRepository = listScope.ServiceProvider.GetRequiredService<ISurveyRepository>();
            var surveys = await surveyRepository.GetAllPublishedPastScheduledCloseAcrossTenants(today, cancellationToken);
            due = surveys.Select(s => (s.Id, s.TenantId)).ToList();
        }

        if (due.Count == 0)
            return;

        var closed = 0;

        foreach (var (surveyId, tenantId) in due)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = _scopeFactory.CreateScope();
            var tenantContext = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            tenantContext.TenantId = tenantId;

            try
            {
                var surveyRepository = scope.ServiceProvider.GetRequiredService<ISurveyRepository>();
                var survey = await surveyRepository.GetById(surveyId, cancellationToken);

                // Re-check status since the worklist was built — an admin may
                // have already closed it manually in the meantime.
                if (survey is null || survey.Status != SurveyStatus.Published)
                    continue;

                survey.Close();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                await unitOfWork.SaveChangesAsync(cancellationToken);
                closed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "SurveyAutoCloseWorker failed to close survey {SurveyId} (tenant {TenantId}).", surveyId, tenantId);
            }
        }

        _logger.LogInformation("SurveyAutoCloseWorker checked {Total} survey(s) past their scheduled close date: {Closed} closed.", due.Count, closed);
    }
}
