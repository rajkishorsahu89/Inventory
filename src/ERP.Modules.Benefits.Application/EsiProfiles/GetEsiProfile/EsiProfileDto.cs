namespace ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;

public record EsiProfileDto(
    Guid Id,
    Guid EmployeeId,
    string EsiNumber,
    bool EsiApplicable,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);
