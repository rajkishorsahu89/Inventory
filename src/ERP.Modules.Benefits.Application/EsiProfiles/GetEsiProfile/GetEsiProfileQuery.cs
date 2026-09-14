using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;

public record GetEsiProfileQuery(Guid EmployeeId) : IRequest<EsiProfileDto?>;
