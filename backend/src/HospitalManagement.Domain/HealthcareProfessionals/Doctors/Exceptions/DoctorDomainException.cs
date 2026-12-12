using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.HealthcareProfessionals.Doctors.Exceptions;

public sealed class DoctorDomainException : DomainException
{
    public DoctorDomainException(string message) : base(message)
    {
    }
}
