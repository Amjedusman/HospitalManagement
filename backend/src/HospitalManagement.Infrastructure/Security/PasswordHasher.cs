using HospitalManagement.Application.Abstractions.Security;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using Microsoft.AspNetCore.Identity;

namespace HospitalManagement.Infrastructure.Security;

public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _passwordHasher;

    public PasswordHasher()
    {
        _passwordHasher = new PasswordHasher<object>();
    }

    public PasswordHash HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var hashedPassword = _passwordHasher.HashPassword(
            new object(),
            password);

        return new PasswordHash(hashedPassword);
    }

    public bool VerifyPassword(
        PasswordHash passwordHash,
        string providedPassword)
    {
        ArgumentNullException.ThrowIfNull(passwordHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(providedPassword);

        var result = _passwordHasher.VerifyHashedPassword(
            new object(),
            passwordHash.Value,
            providedPassword);

        return result != PasswordVerificationResult.Failed;
    }
}