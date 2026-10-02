using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetPhoto;

public record GetEmployeePhotoQuery(Guid EmployeeId) : IRequest<Stream?>;
