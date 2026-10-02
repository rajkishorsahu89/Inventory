using MediatR;

namespace ERP.Modules.HR.Application.Training.GetMyEnrollments;

public class GetMyTrainingEnrollmentsQueryHandler : IRequestHandler<GetMyTrainingEnrollmentsQuery, IReadOnlyList<EnrollmentDto>>
{
    private readonly ITrainingReadService _readService;

    public GetMyTrainingEnrollmentsQueryHandler(ITrainingReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EnrollmentDto>> Handle(GetMyTrainingEnrollmentsQuery request, CancellationToken cancellationToken)
        => _readService.GetEnrollmentsByEmployee(request.EmployeeId, cancellationToken);
}
