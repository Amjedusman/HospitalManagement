using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Notifications.Aggregates;
using HospitalManagement.Domain.Notifications.Enums;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class AppointmentProposalResponseService(
    IAuthRepository accounts, IPatientProfileRepository patients, IAppointmentRequestRepository requests,
    IAppointmentConfirmationRepository appointments, INotificationRepository notifications,
    ISchedulingService scheduling, IUnitOfWork unitOfWork, AppointmentProposalOptions options,
    TimeProvider clock, ITriageAssessmentRepository assessments, ProposalArbitration arbitration) : IAppointmentProposalResponseService
{
    public async Task<ProposalResponseResult> AcceptAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var result = await RespondAsync(accountId, requestId, Action.Accept, null, cancellationToken);
            if (result.Outcome != ProposalResponseOutcome.Contended) return result;
        }
        return new(ProposalResponseOutcome.SlotUnavailable);
    }

    public Task<ProposalResponseResult> RejectAsync(Guid accountId, Guid requestId, string? reason, CancellationToken cancellationToken) =>
        RespondAsync(accountId, requestId, Action.Reject, reason?.Trim(), cancellationToken);

    public Task<ProposalResponseResult> RequestAnotherSlotAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken) =>
        RespondAsync(accountId, requestId, Action.AnotherSlot, null, cancellationToken);

    private async Task<ProposalResponseResult> RespondAsync(Guid accountId, Guid requestId, Action action, string? reason,
        CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Patient })
            return new(ProposalResponseOutcome.Forbidden);

        var patient = await patients.FindByUserAccountIdAsync(accountId, cancellationToken);
        if (patient is null) return new(ProposalResponseOutcome.NotFound);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        var commitUncertain = false;
        try
        {
            var request = await requests.FindOwnedForUpdateAsync(patient.Id, requestId, cancellationToken);
            if (request is null) return new(ProposalResponseOutcome.NotFound);

            var linked = await appointments.FindLinkedAsync(request.Id, cancellationToken);
            if (request.Status == AppointmentRequestStatus.Accepted && action == Action.Accept)
            {
                return IsConfirmedFor(linked, patient.Id) && request.Proposal?.Status == ProposalStatus.Accepted
                    ? Success(request, linked)
                    : new(ProposalResponseOutcome.InvalidState);
            }

            if (linked is not null) return new(ProposalResponseOutcome.NotActionable);
            if (action == Action.Reject && request.Status == AppointmentRequestStatus.Rejected &&
                request.Proposal?.Status == ProposalStatus.Rejected)
            {
                return string.Equals(reason, request.Proposal.RejectionReason, StringComparison.Ordinal)
                    ? Success(request)
                    : new(ProposalResponseOutcome.RejectionMismatch);
            }

            if (action == Action.Reject && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
                return new(ProposalResponseOutcome.InvalidReason);

            var now = clock.GetUtcNow();
            Appointment? appointment = null;
            if (action == Action.AnotherSlot)
            {
                if (!request.CanRequestAnotherSlot()) return new(ProposalResponseOutcome.NotActionable);
                if (request.AnotherSlotRequestedAt.HasValue) return Success(request);
                await arbitration.LockOfferAsync(request, cancellationToken);
                request.RequestAnotherSlot(ProposalCandidateSearch.FloorToMicrosecond(now));
            }
            else
            {
                if (request.AnotherSlotRequestedAt.HasValue || request.Proposal is null)
                    return new(ProposalResponseOutcome.NotActionable);

                var proposal = request.Proposal;
                if (request.Status == AppointmentRequestStatus.Expired && proposal.Status == ProposalStatus.Expired)
                    return new(ProposalResponseOutcome.Expired);

                if (request.Status != AppointmentRequestStatus.ProposalSent || proposal.Status != ProposalStatus.Pending)
                    return new(ProposalResponseOutcome.InvalidState);

                if (proposal.IsExpired(now)) return new(ProposalResponseOutcome.Expired);
                if (action == Action.Reject)
                {
                    await arbitration.LockOfferAsync(request, cancellationToken);
                    now = clock.GetUtcNow();
                    if (proposal.IsExpired(now)) return new(ProposalResponseOutcome.Expired);
                    request.RejectProposal(reason!, now);
                }
                else
                {
                    var assessment = await assessments.FindAsync(request.Id, false, cancellationToken);
                    if (AppointmentProposalPolicy.SavedSchedulingBand(PatientTriageStatus.LatestEntry(assessment),
                            request.LatestTriageDecision) is not { } band || band == UrgencyBand.Emergency ||
                        request.VisitDetails.VisitType is not { } visitType ||
                        !AppointmentProposalPolicy.TryReadRequirements(options, visitType, out var requirements, out var duration, band) ||
                        proposal.DoctorId.HasValue != requirements.RequiresDoctor ||
                        proposal.End - proposal.Start != duration)
                        return new(ProposalResponseOutcome.SlotUnavailable);

                    var visitReason = request.VisitDetails.Selections.Reason;
                    var storedReason = visitReason.Options.FirstOrDefault()?.Name ?? visitReason.OtherText;
                    if (string.IsNullOrWhiteSpace(storedReason) || storedReason.Length > 500)
                        return new(ProposalResponseOutcome.InvalidState);

                    appointment = new Appointment(patient.Id, proposal.DoctorId, proposal.FacilityId, proposal.RoomId,
                        new(proposal.Start, proposal.End), storedReason, visitType, request.Id, proposal.NurseId);
                    var constraints = AppointmentProposalPolicy.ApplyPreferences(requirements, request.AppointmentPreferences);
                    var candidate = new SchedulingCandidate(SchedulingResources.From(appointment), appointment.Schedule, constraints);
                    var priority = await arbitration.LockAndCheckAsync(candidate, band, cancellationToken);
                    if (priority == ProposalPriorityResult.LockSetChanged) return new(ProposalResponseOutcome.Contended);
                    if (priority == ProposalPriorityResult.HigherPriority) return new(ProposalResponseOutcome.SlotUnavailable);
                    var validated = await scheduling.ValidateAndStageAsync(appointment, constraints, cancellationToken);
                    if (!validated.IsSchedulable) return new(ProposalResponseOutcome.SlotUnavailable);

                    now = clock.GetUtcNow();
                    if (proposal.IsExpired(now)) return new(ProposalResponseOutcome.Expired);
                    request.AcceptProposal(now);
                    appointment.Confirm();
                    var acknowledgement = new Notification(accountId, NotificationChannel.InApp, "Appointment confirmed",
                        $"Your appointment is confirmed. Reference {appointment.Id:D}.");
                    acknowledgement.MarkSent();
                    notifications.Add(acknowledgement);
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            try
            {
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                committed = true;
            }
            catch (Exception) when (action == Action.Accept)
            {
                commitUncertain = true;
            }

            if (committed) return Success(request, appointment);
        }
        finally
        {
            if (!committed)
            {
                try
                {
                    await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                }
                catch when (commitUncertain)
                {
                    // A failed rollback cannot establish whether the original commit completed.
                }
            }
        }

        try
        {
            using var reconciliation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var recovered = await appointments.RecoverConfirmationAsync(patient.Id, requestId, reconciliation.Token);
            return recovered is null ? new(ProposalResponseOutcome.OutcomeUnknown)
                : new(ProposalResponseOutcome.Success, recovered);
        }
        catch (Exception)
        {
            return new(ProposalResponseOutcome.OutcomeUnknown);
        }
    }

    internal static bool IsConfirmedFor(Appointment? appointment, Guid patientId) =>
        appointment is { Status: AppointmentStatus.Confirmed, ConfirmedAt: not null } && appointment.PatientId == patientId;

    private static ProposalResponseResult Success(AppointmentRequest request, Appointment? appointment = null) =>
        new(ProposalResponseOutcome.Success, new(request.Id, request.Status.ToString(), request.AnotherSlotRequestedAt,
            request.Proposal?.RejectionReason, appointment?.Id,
            appointment?.ConfirmedAt is { } confirmedAt ? ProposalCandidateSearch.FloorToMicrosecond(confirmedAt) : null));

    private enum Action { Accept, Reject, AnotherSlot }
}
