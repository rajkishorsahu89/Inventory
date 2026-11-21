using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSession;

public class GetCalibrationSessionQueryHandler
    : IRequestHandler<GetCalibrationSessionQuery, CalibrationSessionDto?>
{
    private readonly ICalibrationSessionRepository _repository;
    private readonly IEmployeeReadService _employeeReadService;

    public GetCalibrationSessionQueryHandler(
        ICalibrationSessionRepository repository,
        IEmployeeReadService employeeReadService)
    {
        _repository = repository;
        _employeeReadService = employeeReadService;
    }

    public async Task<CalibrationSessionDto?> Handle(
        GetCalibrationSessionQuery request, CancellationToken cancellationToken)
    {
        var session = await _repository.GetByIdAsync(request.SessionId, cancellationToken);
        if (session is null) return null;

        var employees = (await _employeeReadService.GetAll(cancellationToken))
            .ToDictionary(e => e.Id, e => $"{e.FirstName} {e.LastName}");

        var entries = session.Entries.Select(e => new CalibrationEntryDto(
            e.EmployeeId,
            employees.GetValueOrDefault(e.EmployeeId, "Unknown"),
            e.OriginalRating,
            e.CalibratedRating,
            e.Notes)).ToList();

        return new CalibrationSessionDto(
            session.Id, session.Title,
            session.PeriodStart, session.PeriodEnd,
            session.Status.ToString(),
            session.CreatedAt, session.ClosedAt, entries);
    }
}
