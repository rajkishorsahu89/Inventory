using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.ShiftRota;

public class ShiftRotaEntry : Entity
{
    public Guid EmployeeId { get; private set; }
    public Guid ShiftId { get; private set; }
    public DateOnly Date { get; private set; }

    private ShiftRotaEntry() { }

    public static ShiftRotaEntry Create(Guid tenantId, Guid employeeId, Guid shiftId, DateOnly date)
    {
        if (employeeId == Guid.Empty)
            throw new DomainException("Employee is required.");
        if (shiftId == Guid.Empty)
            throw new DomainException("Shift is required.");

        return new ShiftRotaEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            ShiftId = shiftId,
            Date = date,
        };
    }

    public void UpdateShift(Guid shiftId)
    {
        if (shiftId == Guid.Empty)
            throw new DomainException("Shift is required.");
        ShiftId = shiftId;
    }
}
