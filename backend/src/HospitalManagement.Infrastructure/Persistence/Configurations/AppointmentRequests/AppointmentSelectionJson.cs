using System.Text.Json;
using System.Text.Json.Serialization;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.AppointmentRequests;

internal static class AppointmentSelectionJson
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    internal static void ConfigureVisit(
        Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<VisitSelections> property) =>
        Configure(property);

    internal static void ConfigureClinicalContext(
        Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<ClinicalContextSelections> property) =>
        Configure(property);

    private static void Configure<T>(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<T> property)
        where T : class
    {
        property.HasColumnType("jsonb").IsRequired().HasConversion(
            new ValueConverter<T, string>(value => Serialize(value), json => Deserialize<T>(json)));
        property.Metadata.SetValueComparer(new ValueComparer<T>(
            (left, right) => left == right || (left != null && right != null && Serialize(left) == Serialize(right)),
            value => value == null ? 0 : Serialize(value).GetHashCode(),
            value => value == null ? null! : Deserialize<T>(Serialize(value))));
    }

    private static string Serialize<T>(T selection) =>
        JsonSerializer.Serialize(new Snapshot<T>(CurrentVersion, selection), Options);

    private static T Deserialize<T>(string json) where T : class
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schemaVersion", out var schemaVersion) ||
                schemaVersion.ValueKind != JsonValueKind.Number || !schemaVersion.TryGetInt32(out var version))
            {
                throw new InvalidOperationException("The appointment selection snapshot has no valid version.");
            }

            return version switch
            {
                1 when root.TryGetProperty("selection", out var selection) =>
                    selection.Deserialize<T>(Options)
                    ?? throw new InvalidOperationException("The appointment selection snapshot is empty."),
                1 => throw new InvalidOperationException("The appointment selection snapshot is incomplete."),
                _ => throw new InvalidOperationException("The appointment selection snapshot version is unsupported.")
            };
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // Clinical snapshot contents must not reach logs or an error response.
            throw new InvalidOperationException("The appointment selection snapshot is invalid.");
        }
    }

    private sealed record Snapshot<T>(int SchemaVersion, T Selection);
}
