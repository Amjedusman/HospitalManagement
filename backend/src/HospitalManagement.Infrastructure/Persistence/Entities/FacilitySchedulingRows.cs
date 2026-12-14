using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Infrastructure.Persistence.Entities;

internal sealed record FacilityVisitTypeRow(Guid FacilityId, VisitType VisitType);
