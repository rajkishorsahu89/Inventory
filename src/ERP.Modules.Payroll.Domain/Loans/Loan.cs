using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.Loans;

public class Loan : Entity
{
    public Guid EmployeeId { get; private set; }
    public decimal PrincipalAmount { get; private set; }
    public decimal MonthlyEmi { get; private set; }
    public int TenureMonths { get; private set; }
    public decimal InterestRateAnnual { get; private set; }
    public string Purpose { get; private set; } = null!;
    public LoanStatus Status { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public DateOnly? DisbursedOn { get; private set; }
    public decimal OutstandingBalance { get; private set; }

    private Loan()
    {
        // EF Core
    }

    public static Loan Request(Guid tenantId, Guid employeeId, decimal principalAmount, decimal monthlyEmi, string purpose)
    {
        if (principalAmount <= 0)
            throw new DomainException("Principal amount must be greater than zero.");

        if (monthlyEmi <= 0 || monthlyEmi > principalAmount)
            throw new DomainException("Monthly EMI must be greater than zero and no more than the principal.");

        return new Loan
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            PrincipalAmount = principalAmount,
            MonthlyEmi = monthlyEmi,
            TenureMonths = (int)Math.Ceiling((double)(principalAmount / monthlyEmi)),
            InterestRateAnnual = 0,
            Purpose = purpose,
            Status = LoanStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
    }

    // Admin disbursement — creates an already-active loan, bypassing the employee request step.
    public static Loan CreateByAdmin(Guid tenantId, Guid employeeId, decimal principalAmount, decimal monthlyEmi,
        int tenureMonths, decimal interestRateAnnual, string purpose, DateOnly disbursedOn, Guid createdBy)
    {
        if (principalAmount <= 0)
            throw new DomainException("Principal amount must be greater than zero.");

        if (monthlyEmi <= 0 || monthlyEmi > principalAmount)
            throw new DomainException("Monthly EMI must be greater than zero and no more than the principal.");

        if (tenureMonths <= 0)
            throw new DomainException("Tenure must be at least one month.");

        return new Loan
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            PrincipalAmount = principalAmount,
            MonthlyEmi = monthlyEmi,
            TenureMonths = tenureMonths,
            InterestRateAnnual = interestRateAnnual,
            Purpose = purpose,
            Status = LoanStatus.Active,
            RequestedAt = DateTime.UtcNow,
            DecidedBy = createdBy,
            DecidedAt = DateTime.UtcNow,
            DisbursedOn = disbursedOn,
            OutstandingBalance = principalAmount
        };
    }

    public void Approve(Guid approverId)
    {
        if (Status != LoanStatus.Pending)
            throw new DomainException($"This loan has already been {Status.ToString().ToLowerInvariant()}.");

        Status = LoanStatus.Active;
        DecidedBy = approverId;
        DecidedAt = DateTime.UtcNow;
        DisbursedOn = DateOnly.FromDateTime(DateTime.UtcNow);
        OutstandingBalance = PrincipalAmount;
    }

    public void Reject(Guid approverId)
    {
        if (Status != LoanStatus.Pending)
            throw new DomainException($"This loan has already been {Status.ToString().ToLowerInvariant()}.");

        Status = LoanStatus.Rejected;
        DecidedBy = approverId;
        DecidedAt = DateTime.UtcNow;
    }

    // Called once per payroll run that includes this employee, with whatever
    // amount was actually affordable that period (see RunPayrollCommandHandler —
    // a scheduled EMI larger than the employee can afford is capped, not refused,
    // so the loan just takes longer to close rather than blocking the run).
    public void RecordRepayment(decimal amount)
    {
        if (Status != LoanStatus.Active)
            throw new DomainException("Only an active loan can have a repayment recorded.");

        if (amount <= 0)
            throw new DomainException("Repayment amount must be greater than zero.");

        if (amount > OutstandingBalance)
            throw new DomainException("Repayment amount cannot exceed the outstanding balance.");

        OutstandingBalance -= amount;

        if (OutstandingBalance == 0)
            Status = LoanStatus.Closed;
    }

    // Compensates a reversed or discarded payroll run's repayment — reopens a
    // Closed loan back to Active if the repayment being reversed was the one
    // that closed it. Callers must guard against reopening into a second Active
    // loan for the same employee (the filtered unique index only catches this at
    // save time, as an unmapped constraint failure).
    public void ReverseRepayment(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Repayment amount to reverse must be greater than zero.");

        OutstandingBalance += amount;

        if (Status == LoanStatus.Closed)
            Status = LoanStatus.Active;
    }
}
