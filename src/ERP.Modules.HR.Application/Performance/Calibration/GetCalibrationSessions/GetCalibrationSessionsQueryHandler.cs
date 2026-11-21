using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSessions;

public class GetCalibrationSessionsQueryHandler
    : IRequestHandler<GetCalibrationSessionsQuery, IReadOnlyList<CalibrationSessionSummaryDto>>
{
    private readonly ICalibrationSessionRepository _repository;

    public GetCalibrationSessionsQueryHandler(ICalibrationSessionRepository repository)
        => _repository = repository;

    public async Task<IReadOnlyList<CalibrationSessionSummaryDto>> Handle(
        GetCalibrationSessionsQuery request, CancellationToken cancellationToken)
    {
        var sessions = await _repository.GetAllAsync(cancellationToken);
        return sessions.Select(s => new CalibrationSessionSummaryDto(
            s.Id, s.Title, s.PeriodStart, s.PeriodEnd,
            s.Status.ToString(), s.Entries.Count, s.CreatedAt)).ToList();
    }
}
