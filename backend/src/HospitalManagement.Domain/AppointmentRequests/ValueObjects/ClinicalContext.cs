using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record ClinicalContext
{
    public ClinicalContextSelections Selections { get; }
    public PregnancyStatus? PregnancyStatus { get; }

    public ClinicalContext(ClinicalContextSelections selections, PregnancyStatus? pregnancyStatus = null)
    {
        ArgumentNullException.ThrowIfNull(selections);
        if (pregnancyStatus is { } value && !Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(pregnancyStatus));
        }

        Selections = selections;
        PregnancyStatus = pregnancyStatus;
    }
}
