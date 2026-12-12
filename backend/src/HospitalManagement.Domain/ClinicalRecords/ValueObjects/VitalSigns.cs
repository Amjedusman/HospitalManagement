namespace HospitalManagement.Domain.ClinicalRecords.ValueObjects;

public sealed record VitalSigns
{
    public decimal? TemperatureCelsius { get; }
    public int? SystolicBloodPressure { get; }
    public int? DiastolicBloodPressure { get; }
    public int? HeartRate { get; }
    public int? RespiratoryRate { get; }
    public int? OxygenSaturation { get; }
    public decimal? WeightKg { get; }
    public decimal? HeightCm { get; }

    public VitalSigns(
        decimal? temperatureCelsius = null,
        int? systolicBloodPressure = null,
        int? diastolicBloodPressure = null,
        int? heartRate = null,
        int? respiratoryRate = null,
        int? oxygenSaturation = null,
        decimal? weightKg = null,
        decimal? heightCm = null)
    {
        if (temperatureCelsius is < 30m or > 45m)
        {
            throw new ArgumentException("Temperature must be between 30 and 45 Celsius.", nameof(temperatureCelsius));
        }

        if (systolicBloodPressure is < 50 or > 300)
        {
            throw new ArgumentException("Systolic blood pressure is outside the accepted range.", nameof(systolicBloodPressure));
        }

        if (diastolicBloodPressure is < 30 or > 200)
        {
            throw new ArgumentException("Diastolic blood pressure is outside the accepted range.", nameof(diastolicBloodPressure));
        }

        if (systolicBloodPressure.HasValue &&
            diastolicBloodPressure.HasValue &&
            systolicBloodPressure <= diastolicBloodPressure)
        {
            throw new ArgumentException("Systolic pressure must be greater than diastolic pressure.", nameof(systolicBloodPressure));
        }

        if (heartRate is < 20 or > 300)
        {
            throw new ArgumentException("Heart rate is outside the accepted range.", nameof(heartRate));
        }

        if (respiratoryRate is < 4 or > 80)
        {
            throw new ArgumentException("Respiratory rate is outside the accepted range.", nameof(respiratoryRate));
        }

        if (oxygenSaturation is < 50 or > 100)
        {
            throw new ArgumentException("Oxygen saturation must be between 50 and 100.", nameof(oxygenSaturation));
        }

        if (weightKg is < 0.5m or > 500m)
        {
            throw new ArgumentException("Weight is outside the accepted range.", nameof(weightKg));
        }

        if (heightCm is < 20m or > 300m)
        {
            throw new ArgumentException("Height is outside the accepted range.", nameof(heightCm));
        }

        if (temperatureCelsius is null &&
            systolicBloodPressure is null &&
            diastolicBloodPressure is null &&
            heartRate is null &&
            respiratoryRate is null &&
            oxygenSaturation is null &&
            weightKg is null &&
            heightCm is null)
        {
            throw new ArgumentException("At least one vital sign is required.");
        }

        TemperatureCelsius = temperatureCelsius;
        SystolicBloodPressure = systolicBloodPressure;
        DiastolicBloodPressure = diastolicBloodPressure;
        HeartRate = heartRate;
        RespiratoryRate = respiratoryRate;
        OxygenSaturation = oxygenSaturation;
        WeightKg = weightKg;
        HeightCm = heightCm;
    }
}
