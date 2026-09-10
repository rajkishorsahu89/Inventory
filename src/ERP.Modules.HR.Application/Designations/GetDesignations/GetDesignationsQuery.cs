using MediatR;

namespace ERP.Modules.HR.Application.Designations.GetDesignations;

public record GetDesignationsQuery : IRequest<IReadOnlyList<DesignationDto>>;
