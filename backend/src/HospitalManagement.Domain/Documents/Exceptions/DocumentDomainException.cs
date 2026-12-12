using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Documents.Exceptions;

public sealed class DocumentDomainException : DomainException
{
    public DocumentDomainException(string message) : base(message)
    {
    }
}
