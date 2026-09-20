using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;

public record CreateEmployeeCaseCommand(
    Guid EmployeeId, string Type, string Description, string? RelatedParty) : IRequest<Guid>;
