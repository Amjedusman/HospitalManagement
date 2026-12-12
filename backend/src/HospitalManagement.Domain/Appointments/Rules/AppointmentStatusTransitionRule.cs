using HospitalManagement.Domain.Appointments.Enums;

namespace HospitalManagement.Domain.Appointments.Rules;

public static class AppointmentStatusTransitionRule
{
    public static bool CanConfirm(AppointmentStatus status) => status == AppointmentStatus.Scheduled;

    public static bool CanReschedule(AppointmentStatus status) =>
        status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed;

    public static bool CanCancel(AppointmentStatus status) =>
        status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed;

    public static bool CanComplete(AppointmentStatus status) => status == AppointmentStatus.Confirmed;

    public static bool CanMarkNoShow(AppointmentStatus status) => status == AppointmentStatus.Confirmed;

    public static bool IsTerminal(AppointmentStatus status) =>
        status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow;
}
