using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.UserAccounts.Exceptions;

public sealed class UserAccountDomainException : DomainException
{
    public UserAccountDomainException(string message) : base(message)
    {
    }
}
