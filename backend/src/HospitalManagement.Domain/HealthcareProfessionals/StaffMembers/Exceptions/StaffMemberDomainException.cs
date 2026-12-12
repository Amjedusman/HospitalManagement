using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Exceptions;

public sealed class StaffMemberDomainException : DomainException
{
    public StaffMemberDomainException(string message) : base(message)
    {
    }
}
