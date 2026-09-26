using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdatePersonalDetails;

public class UpdateEmployeePersonalDetailsCommandHandler : IRequestHandler<UpdateEmployeePersonalDetailsCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateEmployeePersonalDetailsCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateEmployeePersonalDetailsCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        Gender? gender = request.Gender is null ? null : Enum.Parse<Gender>(request.Gender);
        MaritalStatus? maritalStatus = request.MaritalStatus is null ? null : Enum.Parse<MaritalStatus>(request.MaritalStatus);

        employee.UpdatePersonalDetails(
            request.DateOfBirth, gender, maritalStatus, request.BloodGroup,
            request.PersonalPhone, request.PersonalEmail, request.Address,
            request.EmergencyContactName, request.EmergencyContactRelationship, request.EmergencyContactPhone,
            request.NationalId, request.Pan, request.State,
            request.BankAccountNumber, request.BankIfscCode, request.BankAccountHolderName,
            request.AadharNumber, request.PassportNumber, request.DrivingLicenseNumber);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
