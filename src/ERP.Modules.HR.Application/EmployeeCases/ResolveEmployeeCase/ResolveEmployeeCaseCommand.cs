using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.ResolveEmployeeCase;

public record ResolveEmployeeCaseCommand(Guid CaseId, string ResolutionNotes) : IRequest;
