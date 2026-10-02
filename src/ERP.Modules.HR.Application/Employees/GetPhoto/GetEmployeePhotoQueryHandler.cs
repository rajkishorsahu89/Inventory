using ERP.Modules.HR.Application.Employees.Documents;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetPhoto;

public class GetEmployeePhotoQueryHandler : IRequestHandler<GetEmployeePhotoQuery, Stream?>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeDocumentStorage _storage;

    public GetEmployeePhotoQueryHandler(IEmployeeRepository employeeRepository, IEmployeeDocumentStorage storage)
    {
        _employeeRepository = employeeRepository;
        _storage = storage;
    }

    public async Task<Stream?> Handle(GetEmployeePhotoQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken);
        if (employee?.PhotoKey is null)
            return null;

        return await _storage.Open(employee.PhotoKey, cancellationToken);
    }
}
