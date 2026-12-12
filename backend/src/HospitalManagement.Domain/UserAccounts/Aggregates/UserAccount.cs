using HospitalManagement.Domain.UserAccounts.Exceptions;
using HospitalManagement.Domain.UserAccounts.ValueObjects;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Domain.UserAccounts.Aggregates;

/// <summary>
/// Non-root entity holding authentication/account state. It is intentionally not
/// an Aggregate Root and no repository is defined for it. Its owning aggregate is
/// not defined by the approved model; that modelling gap is tracked by the team.
/// </summary>
public sealed class UserAccount
{
    public Guid Id { get; private set; }
    public EmailAddress Email { get; private set; } = null!;
    public PasswordHash PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private UserAccount()
    {
    }

    public UserAccount(EmailAddress email, PasswordHash passwordHash, UserRole role)
    {
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));
        
        Id = Guid.NewGuid();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
        if (!Enum.IsDefined(role))
        {
            throw new UserAccountDomainException("User role is not valid.");
        }
        Role = role;
    }

    public void ChangeEmail(EmailAddress newEmail)
    {
        Email = newEmail ?? throw new ArgumentNullException(nameof(newEmail));
        Touch();
    }

    public void UpdatePasswordHash(PasswordHash newPasswordHash)
    {
        PasswordHash = newPasswordHash ?? throw new ArgumentNullException(nameof(newPasswordHash));
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
        {
            throw new UserAccountDomainException("User account is already active.");
        }

        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            throw new UserAccountDomainException("User account is already inactive.");
        }

        IsActive = false;
        Touch();
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw new UserAccountDomainException("User account is inactive.");
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
