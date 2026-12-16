using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Exceptions;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Services;

namespace HospitalManagement.Domain.Tests;

public sealed class SchedulingTests
{
    [Fact]
    public void CoverageAllowsAdjacentPeriodsAndRejectsGaps()
    {
        var start = new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
        var middle = start.AddMinutes(30);
        var end = start.AddHours(1);

        Assert.True(SchedulingConflictPolicy.Covers([(middle, end), (start, middle)], start, end));
        Assert.False(SchedulingConflictPolicy.Covers([(start, middle), (middle.AddMinutes(1), end)], start, end));
        Assert.False(SchedulingConflictPolicy.Overlaps(start, middle, middle, end));
        Assert.Throws<ArgumentException>(() => new AppointmentSchedule(start, start));
    }

    [Fact]
    public void AvailabilityUsesUtcDateAndTracksBooking()
    {
        var start = new DateTimeOffset(2026, 12, 15, 1, 0, 0, TimeSpan.FromHours(5.5));
        var facility = Guid.NewGuid();
        var appointment = Guid.NewGuid();
        var period = Availability.CreateSeeded(AvailabilityResourceType.Room, Guid.NewGuid(), facility, start);

        Assert.Equal(new DateOnly(2026, 12, 14), period.Date);
        Assert.Equal(TimeSpan.Zero, period.Start.Offset);
        Assert.Equal(facility, period.FacilityId);
        Assert.True(period.IsSeeded);
        period.Book(appointment);
        Assert.Equal(appointment, period.BookedAppointmentId);
        period.Release();
        Assert.Null(period.BookedAppointmentId);
        period.Reschedule(start.AddDays(1), start.AddDays(1).AddMinutes(30));
        Assert.Equal(new DateOnly(2026, 12, 15), period.Date);
    }

    [Theory]
    [InlineData(VisitType.Consultation, true)]
    [InlineData(VisitType.FollowUp, true)]
    [InlineData(VisitType.Lab, false)]
    [InlineData(VisitType.Immunization, false)]
    [InlineData(VisitType.Procedure, true)]
    public void AppointmentDoctorMustMatchVisitType(VisitType visitType, bool requiresDoctor)
    {
        var start = DateTimeOffset.UtcNow.AddHours(1);
        var schedule = new AppointmentSchedule(start, start.AddMinutes(30));
        var doctor = Guid.NewGuid();
        var appointment = new Appointment(Guid.NewGuid(), requiresDoctor ? doctor : null,
            Guid.NewGuid(), Guid.NewGuid(), schedule, "Test", visitType);
        Assert.Equal(visitType, appointment.VisitType);
        Assert.Equal(requiresDoctor, appointment.DoctorId.HasValue);
        Assert.Throws<AppointmentDomainException>(() => new Appointment(Guid.NewGuid(), requiresDoctor ? null : doctor,
            Guid.NewGuid(), Guid.NewGuid(), schedule, "Test", visitType));
    }

    [Fact]
    public void AppointmentStoresOptionalNurse()
    {
        var patient = Guid.NewGuid();
        var doctor = Guid.NewGuid();
        var facility = Guid.NewGuid();
        var nurse = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow;
        var schedule = new AppointmentSchedule(start, start.AddHours(1));

        Assert.Null(new Appointment(patient, doctor, facility, null, schedule, "Test", VisitType.Consultation).NurseId);
        Assert.Equal(nurse, new Appointment(patient, doctor, facility, null, schedule, "Test", VisitType.Consultation, nurseId: nurse).NurseId);
        Assert.Throws<AppointmentDomainException>(() =>
            new Appointment(patient, doctor, facility, null, schedule, "Test", VisitType.Consultation, nurseId: Guid.Empty));
    }
}
