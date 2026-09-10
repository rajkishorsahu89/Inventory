using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Branches;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Branches.DeleteBranch;

public class DeleteBranchCommandHandler : IRequestHandler<DeleteBranchCommand>
{
    private readonly IBranchRepository _branchRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteBranchCommandHandler(IBranchRepository branchRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteBranchCommand request, CancellationToken cancellationToken)
    {
        var branch = await _branchRepository.GetById(request.BranchId, cancellationToken)
            ?? throw new DomainException("Branch not found.");

        if (await _employeeRepository.AnyWithBranchId(request.BranchId, cancellationToken))
            throw new DomainException($"Cannot delete '{branch.Name}' — one or more employees are still assigned to it.");

        await _branchRepository.Remove(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
