using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Exceptions;

namespace HospitalManagement.Domain.Tests;

public sealed class DoctorDepartmentTests
{
    [Theory]
    [InlineData("General Medicine")]
    [InlineData("  General Medicine  ")]
    public void StoresTrimmedDepartment(string department)
    {
        var doctor = new Doctor(Guid.NewGuid(), "Avery", "Patel", department);

        Assert.Equal("General Medicine", doctor.Department);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    [InlineData(" unassigned ")]
    public void RejectsInvalidDepartment(string? department)
    {
        Assert.Throws<DoctorDomainException>(() => new Doctor(Guid.NewGuid(), "Avery", "Patel", department!));
    }

    [Fact]
    public void EnforcesDepartmentLengthAfterTrimming()
    {
        var maximum = new string('A', 100);
        var doctor = new Doctor(Guid.NewGuid(), "Avery", "Patel", $" {maximum} ");

        Assert.Equal(maximum, doctor.Department);
        Assert.Throws<DoctorDomainException>(() =>
            new Doctor(Guid.NewGuid(), "Avery", "Patel", maximum + "A"));
    }
}
