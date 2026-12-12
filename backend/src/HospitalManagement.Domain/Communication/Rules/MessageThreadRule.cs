using HospitalManagement.Domain.Communication.Exceptions;

namespace HospitalManagement.Domain.Communication.Rules;

public static class MessageThreadRule
{
    public static bool CanPostMessage(bool isClosed) => !isClosed;

    public static void EnsureCanPostMessage(bool isClosed)
    {
        if (isClosed)
        {
            throw new CommunicationDomainException("Messages cannot be posted to a closed thread.");
        }
    }
}
