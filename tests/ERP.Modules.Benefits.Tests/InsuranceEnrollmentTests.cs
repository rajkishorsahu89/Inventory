using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class InsuranceEnrollmentTests
{
    [Fact]
    public void Enrol_SetsStatusActive()
    {
        var enrollment = InsuranceEnrollment.Enrol(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(InsuranceEnrollmentStatus.Active, enrollment.Status);
        Assert.Null(enrollment.CancelledAt);
    }

    [Fact]
    public void Cancel_WhenActive_SetsCancelled()
    {
        var enrollment = InsuranceEnrollment.Enrol(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        enrollment.Cancel();

        Assert.Equal(InsuranceEnrollmentStatus.Cancelled, enrollment.Status);
        Assert.NotNull(enrollment.CancelledAt);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsDomainException()
    {
        var enrollment = InsuranceEnrollment.Enrol(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        enrollment.Cancel();

        Assert.Throws<DomainException>(() => enrollment.Cancel());
    }
}
