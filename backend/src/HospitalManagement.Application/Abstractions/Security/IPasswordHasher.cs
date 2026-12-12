using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Application.Abstractions.Security;

public interface IPasswordHasher
{
    PasswordHash HashPassword(string password);

    bool VerifyPassword(
        PasswordHash passwordHash,
        string providedPassword);
}