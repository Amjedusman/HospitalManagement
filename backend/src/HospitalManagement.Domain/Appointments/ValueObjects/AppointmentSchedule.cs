namespace HospitalManagement.Domain.Appointments.ValueObjects;

public sealed record AppointmentSchedule
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    public AppointmentSchedule(DateTimeOffset start, DateTimeOffset end)
    {
        if (start == default)
        {
            throw new ArgumentException("Appointment start is required.", nameof(start));
        }

        if (end <= start)
        {
            throw new ArgumentException("Appointment end must be after start.", nameof(end));
        }

        Start = start;
        End = end;
    }

    public TimeSpan Duration => End - Start;
}
