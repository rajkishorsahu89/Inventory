using MediatR;

namespace ERP.Modules.HR.Application.Employees.SetPhoto;

public record SetEmployeePhotoCommand(Guid EmployeeId, string FileExtension, Stream Content) : IRequest;
