using System.Text.RegularExpressions;

namespace HospitalManagement.Domain.Patients.ValueObjects;

public sealed record PhoneNumber
{
    private static readonly Regex AllowedCharacters = new(@"^[0-9+\-()\s]+$", RegexOptions.Compiled);

    public string Value { get; }

    public PhoneNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Phone number is required.", nameof(value));
        }

        var trimmed = value.Trim();
        if (trimmed.Length < 7 ||
            trimmed.Length > 20 ||
            !AllowedCharacters.IsMatch(trimmed) ||
            trimmed.Count(char.IsDigit) < 7)
        {
            throw new ArgumentException("Phone number is not valid.", nameof(value));
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}
