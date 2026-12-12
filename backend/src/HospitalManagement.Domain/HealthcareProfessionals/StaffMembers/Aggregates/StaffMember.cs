using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Enums;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Exceptions;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Rules;

namespace HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;

public sealed class StaffMember
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public StaffRole StaffRole { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private StaffMember()
    {
    }

    public StaffMember(Guid userAccountId, string firstName, string lastName, StaffRole staffRole)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new StaffMemberDomainException("User account id is required.");
        }

        if (!Enum.IsDefined(staffRole))
        {
            throw new StaffMemberDomainException("Staff role is not valid.");
        }

        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
        UserAccountId = userAccountId;
        StaffRole = staffRole;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateName(string firstName, string lastName)
    {
        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
    }

    public void ChangeRole(StaffRole newRole)
    {
        if (!Enum.IsDefined(newRole))
        {
            throw new StaffMemberDomainException("Staff role is not valid.");
        }

        if (newRole == StaffRole)
        {
            throw new StaffMemberDomainException("Staff member already has this role.");
        }

        StaffRole = newRole;
    }

    public void EnsureCanPerform(StaffAction action) => StaffRolePolicy.EnsureCanPerform(StaffRole, action);

    private static string ValidateName(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Name is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Name cannot exceed 100 characters.", paramName);
        }

        return trimmed;
    }
}
