using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared Fluent API helpers used by the capability-specific configurations.
/// Enums are stored as their names so that reordering numeric values does not
/// silently reinterpret persisted data.
/// </summary>
internal static class PersistenceMappingExtensions
{
    private const int EnumNameMaxLength = 50;

    internal static PropertyBuilder<TEnum> HasStringEnumConversion<TEnum>(
        this PropertyBuilder<TEnum> builder)
        where TEnum : struct, Enum
        => builder.HasConversion<string>().HasMaxLength(EnumNameMaxLength);

    internal static PropertyBuilder<TEnum?> HasStringEnumConversion<TEnum>(
        this PropertyBuilder<TEnum?> builder)
        where TEnum : struct, Enum
        => builder.HasConversion<string>().HasMaxLength(EnumNameMaxLength);
}
