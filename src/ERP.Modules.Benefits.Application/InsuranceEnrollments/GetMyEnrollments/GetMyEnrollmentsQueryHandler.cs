using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.GetMyEnrollments;

public class GetMyEnrollmentsQueryHandler : IRequestHandler<GetMyEnrollmentsQuery, IReadOnlyList<EnrollmentDto>>
{
    private readonly IEnrollmentReadService _enrollmentReadService;

    public GetMyEnrollmentsQueryHandler(IEnrollmentReadService enrollmentReadService)
    {
        _enrollmentReadService = enrollmentReadService;
    }

    public Task<IReadOnlyList<EnrollmentDto>> Handle(GetMyEnrollmentsQuery request, CancellationToken cancellationToken)
        => _enrollmentReadService.GetForEmployee(request.EmployeeId, cancellationToken);
}
