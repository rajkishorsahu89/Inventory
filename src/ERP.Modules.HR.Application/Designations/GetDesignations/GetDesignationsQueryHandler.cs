using MediatR;

namespace ERP.Modules.HR.Application.Designations.GetDesignations;

public class GetDesignationsQueryHandler : IRequestHandler<GetDesignationsQuery, IReadOnlyList<DesignationDto>>
{
    private readonly IDesignationReadService _designationReadService;

    public GetDesignationsQueryHandler(IDesignationReadService designationReadService)
    {
        _designationReadService = designationReadService;
    }

    public Task<IReadOnlyList<DesignationDto>> Handle(GetDesignationsQuery request, CancellationToken cancellationToken)
        => _designationReadService.GetAll(cancellationToken);
}
