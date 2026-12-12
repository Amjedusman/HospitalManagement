namespace HospitalManagement.Domain.Medications.ValueObjects;

public sealed record Dosage
{
    public decimal Amount { get; }
    public string Unit { get; }
    public string Frequency { get; }

    public Dosage(decimal amount, string unit, string frequency)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Dosage amount must be greater than zero.", nameof(amount));
        }

        if (string.IsNullOrWhiteSpace(unit))
        {
            throw new ArgumentException("Dosage unit is required.", nameof(unit));
        }

        if (string.IsNullOrWhiteSpace(frequency))
        {
            throw new ArgumentException("Dosage frequency is required.", nameof(frequency));
        }

        var trimmedUnit = unit.Trim();
        var trimmedFrequency = frequency.Trim();
        if (trimmedUnit.Length > 50)
        {
            throw new ArgumentException("Dosage unit cannot exceed 50 characters.", nameof(unit));
        }

        if (trimmedFrequency.Length > 100)
        {
            throw new ArgumentException("Dosage frequency cannot exceed 100 characters.", nameof(frequency));
        }

        Amount = amount;
        Unit = trimmedUnit;
        Frequency = trimmedFrequency;
    }

    public override string ToString() => $"{Amount} {Unit} {Frequency}";
}
