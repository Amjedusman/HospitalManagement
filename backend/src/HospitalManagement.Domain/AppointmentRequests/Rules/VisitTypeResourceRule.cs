using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.Rules;

public static class VisitTypeResourceRule
{
    public static bool RequiresDoctor(VisitType visitType) =>
        visitType is VisitType.Consultation or VisitType.FollowUp or VisitType.Procedure;
}
