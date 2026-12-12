namespace HospitalManagement.Application.Abstractions.Persistence;

public sealed class TriageWriteConflictException(Exception innerException)
    : Exception("The appointment request changed during triage.", innerException);
