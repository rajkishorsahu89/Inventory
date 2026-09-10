using MediatR;

namespace ERP.Modules.HR.Application.Designations.DeleteDesignation;

public record DeleteDesignationCommand(Guid DesignationId) : IRequest;
