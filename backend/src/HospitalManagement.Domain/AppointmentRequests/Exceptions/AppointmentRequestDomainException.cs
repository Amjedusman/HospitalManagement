using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.AppointmentRequests.Exceptions;

public sealed class AppointmentRequestDomainException : DomainException
{
    public AppointmentRequestDomainException(string message) : base(message)
    {
    }
}
