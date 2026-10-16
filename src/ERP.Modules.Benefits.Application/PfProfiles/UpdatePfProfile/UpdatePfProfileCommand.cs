using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.UpdatePfProfile;

public record UpdatePfProfileCommand(
    Guid EmployeeId,
    string Uan,
    bool PensionApplicable,
    decimal VoluntaryPfPercentage) : IRequest;
