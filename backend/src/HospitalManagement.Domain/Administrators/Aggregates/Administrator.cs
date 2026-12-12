using HospitalManagement.Domain.Administrators.Exceptions;

namespace HospitalManagement.Domain.Administrators.Aggregates;

public sealed class Administrator
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private Administrator()
    {
    }

    public Administrator(Guid userAccountId, string firstName, string lastName)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new AdministratorDomainException("User account id is required.");
        }

        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
        UserAccountId = userAccountId;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateName(string firstName, string lastName)
    {
        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
    }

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
