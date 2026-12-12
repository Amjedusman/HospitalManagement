namespace HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

public sealed record FacilityAddress
{
    public string Street { get; }
    public string City { get; }
    public string State { get; }
    public string PostalCode { get; }
    public string Country { get; }

    public FacilityAddress(string street, string city, string state, string postalCode, string country)
    {
        Street = Require(street, nameof(street), 200);
        City = Require(city, nameof(city), 100);
        State = Optional(state, nameof(state), 100);
        PostalCode = Optional(postalCode, nameof(postalCode), 20);
        Country = Require(country, nameof(country), 100);
    }

    private static string Require(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Facility address value is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Facility address value cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }

    private static string Optional(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Facility address value cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }
}
