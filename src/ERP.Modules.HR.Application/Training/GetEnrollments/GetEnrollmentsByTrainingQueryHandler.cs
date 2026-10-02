using MediatR;

namespace ERP.Modules.HR.Application.Training.GetEnrollments;

public class GetEnrollmentsByTrainingQueryHandler : IRequestHandler<GetEnrollmentsByTrainingQuery, IReadOnlyList<EnrollmentDto>>
{
    private readonly ITrainingReadService _readService;

    public GetEnrollmentsByTrainingQueryHandler(ITrainingReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EnrollmentDto>> Handle(GetEnrollmentsByTrainingQuery request, CancellationToken cancellationToken)
        => _readService.GetEnrollmentsByTraining(request.TrainingId, cancellationToken);
}
