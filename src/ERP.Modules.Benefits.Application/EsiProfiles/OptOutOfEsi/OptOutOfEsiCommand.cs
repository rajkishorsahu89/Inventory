using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.OptOutOfEsi;

public record OptOutOfEsiCommand(Guid EmployeeId) : IRequest;
