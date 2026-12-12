namespace HospitalManagement.Application.Features.AppointmentRequests;

public enum AppointmentRequestOutcome
{
    Success,
    Forbidden,
    NotFound,
    Conflict,
    Invalid,
    Disabled,
    SettingsUnavailable
}

public sealed record AppointmentRequestResult<T>(
    AppointmentRequestOutcome Outcome,
    T? Value = null,
    IReadOnlyDictionary<string, string[]>? Errors = null) where T : class;
