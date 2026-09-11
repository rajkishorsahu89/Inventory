using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class GetEmployeeDocumentsQueryHandler : IRequestHandler<GetEmployeeDocumentsQuery, IReadOnlyList<EmployeeDocumentDto>>
{
    private readonly IEmployeeDocumentReadService _readService;

    public GetEmployeeDocumentsQueryHandler(IEmployeeDocumentReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeDocumentDto>> Handle(GetEmployeeDocumentsQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
