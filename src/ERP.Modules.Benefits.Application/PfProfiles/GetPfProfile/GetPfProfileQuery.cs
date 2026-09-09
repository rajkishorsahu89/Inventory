using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;

public record GetPfProfileQuery(Guid EmployeeId) : IRequest<PfProfileDto?>;
