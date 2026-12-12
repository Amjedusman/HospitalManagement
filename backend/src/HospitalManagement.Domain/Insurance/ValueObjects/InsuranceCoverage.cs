namespace HospitalManagement.Domain.Insurance.ValueObjects;

public sealed record InsuranceCoverage
{
    public decimal CoveragePercentage { get; }
    public decimal CopayAmount { get; }
    public string Currency { get; }

    public InsuranceCoverage(decimal coveragePercentage, decimal copayAmount, string currency)
    {
        if (coveragePercentage is < 0 or > 100)
        {
            throw new ArgumentException("Coverage percentage must be between 0 and 100.", nameof(coveragePercentage));
        }

        if (copayAmount < 0)
        {
            throw new ArgumentException("Copay amount cannot be negative.", nameof(copayAmount));
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3 || !normalizedCurrency.All(char.IsLetter))
        {
            throw new ArgumentException("Currency must be a three-letter code.", nameof(currency));
        }

        CoveragePercentage = coveragePercentage;
        CopayAmount = decimal.Round(copayAmount, 2, MidpointRounding.AwayFromZero);
        Currency = normalizedCurrency;
    }
}
