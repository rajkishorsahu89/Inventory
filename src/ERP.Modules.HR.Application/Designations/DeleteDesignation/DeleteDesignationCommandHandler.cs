using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Designations.DeleteDesignation;

public class DeleteDesignationCommandHandler : IRequestHandler<DeleteDesignationCommand>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDesignationCommandHandler(IDesignationRepository designationRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteDesignationCommand request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetById(request.DesignationId, cancellationToken)
            ?? throw new DomainException("Designation not found.");

        if (await _employeeRepository.AnyWithDesignationId(request.DesignationId, cancellationToken))
            throw new DomainException($"Cannot delete '{designation.Name}' — one or more employees are still assigned to it.");

        await _designationRepository.Remove(designation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
