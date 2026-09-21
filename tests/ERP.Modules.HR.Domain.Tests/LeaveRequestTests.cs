using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Leave;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class LeaveRequestTests
{
    private static readonly DateOnly Start = new(2026, 3, 10);
    private static readonly DateOnly End = new(2026, 3, 12);

    [Fact]
    public void Request_WithValidDates_IsPending()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Casual", Start, End, "Family event");

        Assert.Equal(LeaveStatus.Pending, request.Status);
    }

    [Fact]
    public void Request_WithEndDateBeforeStartDate_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Casual", End, Start, "Invalid"));
    }

    [Fact]
    public void Request_WithNoLeaveType_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "", Start, End, "Invalid"));
    }

    [Fact]
    public void Approve_WhenPending_SetsApprovedAndDecidedBy()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Sick", Start, End, "Flu");
        var approverId = Guid.NewGuid();

        request.Approve(approverId);

        Assert.Equal(LeaveStatus.Approved, request.Status);
        Assert.Equal(approverId, request.DecidedBy);
        Assert.NotNull(request.DecidedAt);
    }

    [Fact]
    public void Approve_WhenAlreadyDecided_ThrowsDomainException()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Sick", Start, End, "Flu");
        request.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => request.Approve(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_WhenPending_SetsRejected()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Earned", Start, End, "Vacation");

        request.Reject(Guid.NewGuid());

        Assert.Equal(LeaveStatus.Rejected, request.Status);
    }

    [Fact]
    public void Cancel_WhenPending_SetsCancelled()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Casual", Start, End, "Plans changed");

        request.Cancel();

        Assert.Equal(LeaveStatus.Cancelled, request.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyApproved_ThrowsDomainException()
    {
        var request = LeaveRequest.Request(Guid.NewGuid(), Guid.NewGuid(), "Casual", Start, End, "Plans changed");
        request.Approve(Guid.NewGuid());

        Assert.Throws<DomainException>(() => request.Cancel());
    }
}
