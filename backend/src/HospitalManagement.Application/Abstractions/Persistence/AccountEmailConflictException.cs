namespace HospitalManagement.Application.Abstractions.Persistence;

public sealed class AccountEmailConflictException(Exception innerException)
    : Exception("An account with this email already exists.", innerException);
