using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Infrastructure.Repositories.Appointments;

internal sealed class AppointmentConfirmationRepository(HospitalManagementDbContext dbContext, IServiceScopeFactory scopes)
    : IAppointmentConfirmationRepository
{
    public Task<Appointment?> FindOwnedAppointmentAsync(Guid patientId, Guid appointmentId, CancellationToken cancellationToken) =>
        dbContext.Appointments.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == appointmentId && item.PatientId == patientId, cancellationToken);

    public async Task<Appointment?> FindOwnedAppointmentForUpdateAsync(
        Guid patientId, Guid appointmentId, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Appointment cancellation requires an active transaction.");

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "Id" FROM "Appointments" WHERE "Id" = {appointmentId} AND "PatientId" = {patientId} FOR UPDATE""",
            cancellationToken);
        return await dbContext.Appointments.AsTracking().SingleOrDefaultAsync(
            item => item.Id == appointmentId && item.PatientId == patientId, cancellationToken);
    }

    public Task<Appointment?> FindLinkedAsync(Guid requestId, CancellationToken cancellationToken) =>
        dbContext.Appointments.AsNoTracking().SingleOrDefaultAsync(item => item.AppointmentRequestId == requestId, cancellationToken);

    public async Task<ProposalSlotSummary> ReadSlotAsync(Guid facilityId, Guid? doctorId, Guid? nurseId, Guid? roomId,
        DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken)
    {
        var facility = await dbContext.Facilities.Where(item => item.Id == facilityId)
            .Select(item => new { item.Name, item.TimeZoneId }).SingleOrDefaultAsync(cancellationToken);
        var doctor = doctorId is { } doctorKey
            ? await dbContext.Doctors.Where(item => item.Id == doctorKey)
                .Select(item => item.FirstName + " " + item.LastName).SingleOrDefaultAsync(cancellationToken) ?? "Assigned doctor"
            : "Not assigned";
        var nurse = nurseId is { } nurseKey
            ? await dbContext.Nurses.Where(item => item.Id == nurseKey)
                .Select(item => item.FirstName + " " + item.LastName).SingleOrDefaultAsync(cancellationToken) ?? "Assigned nurse"
            : null;
        var room = roomId is { } roomKey
            ? await dbContext.Rooms.Where(item => item.Id == roomKey).Select(item => item.Name)
                .SingleOrDefaultAsync(cancellationToken) ?? "Assigned room"
            : null;
        return new(facility?.Name ?? "Assigned facility", doctor, nurse, room, facility?.TimeZoneId, start, end);
    }

    public async Task<AppointmentProposalResponse?> RecoverConfirmationAsync(
        Guid patientId, Guid requestId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var requests = scope.ServiceProvider.GetRequiredService<IAppointmentRequestRepository>();
        var confirmations = scope.ServiceProvider.GetRequiredService<IAppointmentConfirmationRepository>();
        await unit.BeginTransactionAsync(cancellationToken);
        try
        {
            var request = await requests.FindOwnedForUpdateAsync(patientId, requestId, cancellationToken);
            if (request is not { Status: AppointmentRequestStatus.Accepted, Proposal.Status: ProposalStatus.Accepted }) return null;

            var appointment = await confirmations.FindLinkedAsync(requestId, cancellationToken);
            return appointment is { Status: AppointmentStatus.Confirmed, ConfirmedAt: { } confirmedAt } &&
                appointment.PatientId == patientId
                ? new(request.Id, request.Status.ToString(), request.AnotherSlotRequestedAt,
                    AppointmentId: appointment.Id, ConfirmedAt: confirmedAt)
                : null;
        }
        finally
        {
            await unit.RollbackTransactionAsync(CancellationToken.None);
        }
    }
}
