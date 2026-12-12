using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Infrastructure.Persistence.Entities;

internal sealed record FacilityWeeklyHoursRow(Guid FacilityId, DayOfWeek Day, int StartMinute, int EndMinute);
internal sealed record FacilityOverrideRow(Guid FacilityId, DateOnly Date);
internal sealed record FacilityOverrideHoursRow(Guid FacilityId, DateOnly Date, int StartMinute, int EndMinute);
internal sealed record FacilityVisitTypeRow(Guid FacilityId, VisitType VisitType);
