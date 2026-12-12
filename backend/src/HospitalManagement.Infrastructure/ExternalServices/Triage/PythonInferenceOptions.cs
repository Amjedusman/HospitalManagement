namespace HospitalManagement.Infrastructure.ExternalServices.Triage;

internal sealed class PythonInferenceOptions
{
    public string? BaseUrl { get; set; }
    public int TimeoutSeconds { get; set; } = 5;
}
