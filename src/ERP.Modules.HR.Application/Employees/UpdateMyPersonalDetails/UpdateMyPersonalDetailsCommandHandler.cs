using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdateMyPersonalDetails;

public class UpdateMyPersonalDetailsCommandHandler : IRequestHandler<UpdateMyPersonalDetailsCommand>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMyPersonalDetailsCommandHandler(
        IEmployeeReadService employeeReadService, IEmployeeRepository employeeRepository,
        ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _employeeRepository = employeeRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateMyPersonalDetailsCommand request, CancellationToken cancellationToken)
    {
        var me = await _employeeReadService.GetByUserId(_currentUserContext.UserId, cancellationToken)
            ?? throw new DomainException("No employee record is linked to your account.");

        var employee = await _employeeRepository.GetById(me.Id, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        // Employee.UpdatePersonalDetails is a full overwrite with no per-field
        // null-means-unchanged semantics, so every HR-only field must be threaded
        // through as-is from the current record — otherwise this self-service call
        // would silently wipe DOB/gender/PAN/bank details etc.
        employee.UpdatePersonalDetails(
            employee.DateOfBirth, employee.Gender, employee.MaritalStatus, employee.BloodGroup,
            request.PersonalPhone, request.PersonalEmail, request.Address,
            request.EmergencyContactName, request.EmergencyContactRelationship, request.EmergencyContactPhone,
            employee.NationalId, employee.Pan, employee.State,
            employee.BankAccountNumber, employee.BankIfscCode, employee.BankAccountHolderName,
            employee.AadharNumber, employee.PassportNumber, employee.DrivingLicenseNumber);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
