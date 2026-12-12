using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Scheduling.Rooms.Exceptions;

public sealed class RoomDomainException : DomainException
{
    public RoomDomainException(string message) : base(message)
    {
    }
}
