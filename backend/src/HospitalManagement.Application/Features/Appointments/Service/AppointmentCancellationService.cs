using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Appointments.DTO.Responses;
using HospitalManagement.Application.Features.Appointments.Interfaces;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.Appointments.Services;

internal sealed class AppointmentCancellationService(
    IAuthRepository accounts, IPatientProfileRepository patients, IAppointmentConfirmationRepository appointments,
    ISchedulingRepository scheduling, IUnitOfWork unitOfWork, TimeProvider clock) : IAppointmentCancellationService
{
    internal static DateTimeOffset Cutoff(Appointment appointment) => appointment.Schedule.Start.ToUniversalTime().AddHours(-24);

    public async Task<AppointmentCancellationResult> CancelAsync(
        Guid accountId, Guid appointmentId, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Patient })
            return new(AppointmentCancellationOutcome.Forbidden);

        var patient = await patients.FindByUserAccountIdAsync(accountId, cancellationToken);
        if (patient is null)
            return new(AppointmentCancellationOutcome.NotFound);

        var snapshot = await appointments.FindOwnedAppointmentAsync(patient.Id, appointmentId, cancellationToken);
        if (snapshot is null)
            return new(AppointmentCancellationOutcome.NotFound);

        var resources = SchedulingResources.From(snapshot);
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            await scheduling.AcquireCancellationLocksAsync(resources, cancellationToken);
            var appointment = await appointments.FindOwnedAppointmentForUpdateAsync(patient.Id, appointmentId, cancellationToken);
            if (appointment is null)
                return new(AppointmentCancellationOutcome.NotFound);
            if (SchedulingResources.From(appointment) != resources || appointment.Schedule != snapshot.Schedule)
                return new(AppointmentCancellationOutcome.Changed);
            if (appointment.Status == AppointmentStatus.Cancelled)
                return new(AppointmentCancellationOutcome.AlreadyCancelled);
            if (appointment.Status != AppointmentStatus.Confirmed)
                return new(AppointmentCancellationOutcome.NotConfirmed);

            var now = clock.GetUtcNow();
            if (now > Cutoff(appointment))
                return new(AppointmentCancellationOutcome.WindowClosed);

            appointment.Cancel("Cancelled by patient", now);
            await scheduling.ReleaseBookedAvailabilityAsync(appointment.Id, resources,
                SchedulingCandidate.ProtectWholeAvailabilitySlots(appointment.Schedule), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            committed = true;

            return new(AppointmentCancellationOutcome.Success, new(appointment.Status.ToString(), now));
        }
        finally
        {
            if (!committed)
                await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
    }
}
