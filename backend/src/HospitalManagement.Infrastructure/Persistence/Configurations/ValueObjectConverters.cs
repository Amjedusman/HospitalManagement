using System.Text.Json;
using System.Text.Json.Serialization;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Patients.ValueObjects;
using HospitalManagement.Domain.UserAccounts.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HospitalManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Converters for value objects that EF cannot construct through owned/complex
/// constructor binding (their constructors take other value objects), and for
/// optional value objects whose non-nullable CLR members cannot be marked nullable.
/// Only underlying values are persisted; ToString() overrides are never used.
/// </summary>
internal static class ValueObjectConverters
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static ValueConverter<EmailAddress, string> EmailAddress { get; } =
        new(value => value.Value, value => new EmailAddress(value));

    internal static ValueConverter<EmailAddress?, string?> NullableEmailAddress { get; } =
        new(value => value == null ? null : value.Value,
            value => value == null ? null : new EmailAddress(value));

    internal static ValueConverter<PhoneNumber, string> PhoneNumber { get; } =
        new(value => value.Value, value => new PhoneNumber(value));

    internal static ValueConverter<Address?, string?> Address { get; } =
        NullableJsonConverter<Address>();

    internal static ValueConverter<AppointmentProposal?, string?> NullableAppointmentProposal { get; } =
        NullableJsonConverter<AppointmentProposal>();
        // Private factory is intentionally used instead of a public generic field so the
        // expression trees remain EF-provider friendly.

    private static ValueConverter<T, string> JsonConverter<T>() =>
        new(value => JsonSerializer.Serialize(value, JsonOptions),
            value => JsonSerializer.Deserialize<T>(value, JsonOptions)!);

    private static ValueConverter<T?, string?> NullableJsonConverter<T>() where T : class =>
        new(value => value == null ? null : JsonSerializer.Serialize(value, JsonOptions),
            value => value == null ? null : JsonSerializer.Deserialize<T>(value, JsonOptions));
}
