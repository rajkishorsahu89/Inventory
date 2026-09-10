using MediatR;

namespace ERP.Modules.HR.Application.Designations.UpdateDesignation;

public record UpdateDesignationCommand(Guid DesignationId, string Name) : IRequest;
