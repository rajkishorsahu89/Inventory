using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.GetAllEnrollments;

public class GetAllEnrollmentsQueryHandler : IRequestHandler<GetAllEnrollmentsQuery, IReadOnlyList<EnrollmentDto>>
{
    private readonly IEnrollmentReadService _enrollmentReadService;

    public GetAllEnrollmentsQueryHandler(IEnrollmentReadService enrollmentReadService)
    {
        _enrollmentReadService = enrollmentReadService;
    }

    public Task<IReadOnlyList<EnrollmentDto>> Handle(GetAllEnrollmentsQuery request, CancellationToken cancellationToken)
        => _enrollmentReadService.GetAll(cancellationToken);
}
