using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Appointments.Exceptions;

public sealed class AppointmentDomainException : DomainException
{
    public AppointmentDomainException(string message) : base(message)
    {
    }
}
