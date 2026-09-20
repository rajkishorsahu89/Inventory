using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.DismissEmployeeCase;

public record DismissEmployeeCaseCommand(Guid CaseId, string ResolutionNotes) : IRequest;
