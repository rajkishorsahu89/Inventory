using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.UpdateEsiProfile;

public record UpdateEsiProfileCommand(Guid EmployeeId, string EsiNumber) : IRequest;
