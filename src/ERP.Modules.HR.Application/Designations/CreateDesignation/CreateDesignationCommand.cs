using MediatR;

namespace ERP.Modules.HR.Application.Designations.CreateDesignation;

public record CreateDesignationCommand(string Name) : IRequest<Guid>;
