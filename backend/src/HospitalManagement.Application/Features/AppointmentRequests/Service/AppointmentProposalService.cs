using System.Data.Common;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class AppointmentProposalService(
    IAuthRepository accounts,
    IPatientProfileRepository patients,
    IAppointmentRequestRepository requests,
    ITriageAssessmentRepository assessments,
    IUnitOfWork unitOfWork,
    ProposalCandidateSearch search,
    ProposalArbitration arbitration,
    ISchedulingService scheduling,
    AppointmentProposalOptions options,
    TimeProvider clock) : IAppointmentProposalService
{
    public Task BeginAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken) =>
        RecordAttemptAsync(accountId, requestId, attemptId, false, cancellationToken);

    public Task<bool> EndInterruptedAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken) =>
        RecordAttemptAsync(accountId, requestId, attemptId, true, cancellationToken);

    private async Task<bool> RecordAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, bool interrupted,
        CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Patient }) return false;
        var patient = await patients.FindByUserAccountIdAsync(accountId, cancellationToken);
        if (patient is null) return false;

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            var request = await requests.FindOwnedForUpdateAsync(patient.Id, requestId, cancellationToken);
            if (request is not { Status: AppointmentRequestStatus.Triaged, Proposal: null } ||
                (interrupted && request.ProposalDiagnostic != $"pending:{attemptId:N}")) return false;

            request.RecordProposalDiagnostic(interrupted ? "scheduling_unavailable" : $"pending:{attemptId:N}");
            if (interrupted)
            {
                var assessment = await assessments.FindAsync(request.Id, false, cancellationToken);
                if (AppointmentProposalPolicy.SavedSchedulingBand(PatientTriageStatus.LatestEntry(assessment),
                        request.LatestTriageDecision) == UrgencyBand.Urgent)
                    request.ReferToClinicalStaff("An urgent appointment slot could not be offered.");
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            committed = true;
            return request.Status == AppointmentRequestStatus.Referred;
        }
        finally
        {
            if (!committed) await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
    }

    public async Task<AppointmentProposalGenerationResult> GenerateAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken, Guid? attemptId = null)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var result = await TryGenerateAsync(accountId, requestId, cancellationToken, attemptId);
            if (result.Outcome != ProposalGenerationOutcome.Contended) return result;
        }
        return new(ProposalGenerationOutcome.Contended, "proposal_contention");
    }

    private async Task<AppointmentProposalGenerationResult> TryGenerateAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken, Guid? attemptId)
    {
        var writing = false;
        try
        {
            var account = await accounts.GetByIdAsync(accountId, cancellationToken);
            if (account is not { IsActive: true, Role: UserRole.Patient })
            {
                return new(ProposalGenerationOutcome.Ineligible, "owner_not_available");
            }

            var patient = await patients.FindByUserAccountIdAsync(accountId, cancellationToken);
            if (patient is null)
            {
                return new(ProposalGenerationOutcome.Ineligible, "owner_not_available");
            }

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            var committed = false;
            try
            {
                var request = await requests.FindOwnedForUpdateAsync(patient.Id, requestId, cancellationToken);
                if (request is null)
                {
                    return new(ProposalGenerationOutcome.Ineligible, "owned_request_not_found");
                }

                if (request.Proposal is { } existing)
                {
                    return request.Status == AppointmentRequestStatus.ProposalSent &&
                        existing.Status == ProposalStatus.Pending && !existing.IsExpired(clock.GetUtcNow())
                        ? new(ProposalGenerationOutcome.Reused, "existing_pending_proposal", request.UpdatedAt)
                        : new(ProposalGenerationOutcome.ExistingProposalPreserved, "existing_proposal_preserved");
                }

                if (request.Status != AppointmentRequestStatus.Triaged ||
                    (attemptId.HasValue && request.ProposalDiagnostic != $"pending:{attemptId:N}"))
                {
                    return new(ProposalGenerationOutcome.Ineligible, "request_not_eligible");
                }

                var assessment = await assessments.FindAsync(request.Id, forUpdate: false, cancellationToken);
                if (AppointmentProposalPolicy.SavedSchedulingBand(PatientTriageStatus.LatestEntry(assessment),
                    request.LatestTriageDecision) is not { } band || band == UrgencyBand.Emergency)
                {
                    return new(ProposalGenerationOutcome.ValidationFailed, "triage_outcome_not_verifiable");
                }

                if (request.VisitDetails.VisitType is not { } visitType)
                {
                    return await FinishUnsuccessfulAsync(new(ProposalGenerationOutcome.ValidationFailed, "visit_type_missing"));
                }

                if (!AppointmentProposalPolicy.TryReadLifetime(options, out var lifetime) ||
                    !AppointmentProposalPolicy.TryReadRequirements(options, visitType, out var requirements, out var duration, band))
                {
                    return await FinishUnsuccessfulAsync(new(ProposalGenerationOutcome.ConfigurationInvalid, "proposal_policy_invalid"));
                }

                var result = await search.FindAsync(patient.Id, request.AppointmentPreferences, band, requirements!,
                    duration, cancellationToken);
                if (result.Candidate is not { } candidate)
                {
                    return await FinishUnsuccessfulAsync(new(result.Outcome, result.ReasonCode));
                }

                var createdAt = clock.GetUtcNow();
                var expiry = CalculateExpiry(createdAt, candidate.Schedule.Start, lifetime);
                if (expiry <= createdAt)
                {
                    // The selected start elapsed during the search. Refresh the window and search again once.
                    result = await search.FindAsync(patient.Id, request.AppointmentPreferences, band, requirements!,
                        duration, cancellationToken);
                    if (result.Candidate is not { } refreshed)
                    {
                        return await FinishUnsuccessfulAsync(new(result.Outcome, result.ReasonCode));
                    }

                    candidate = refreshed;
                    createdAt = clock.GetUtcNow();
                    expiry = CalculateExpiry(createdAt, candidate.Schedule.Start, lifetime);
                    if (expiry <= createdAt)
                    {
                        return await FinishUnsuccessfulAsync(new(ProposalGenerationOutcome.ValidationFailed, "candidate_elapsed"));
                    }
                }

                var priority = await arbitration.LockAndCheckAsync(candidate, band, cancellationToken);
                if (priority != ProposalPriorityResult.Clear || !(await scheduling.ValidateAsync(candidate, cancellationToken)).IsSchedulable)
                    return new(ProposalGenerationOutcome.Contended, "proposal_contention");

                var resources = candidate.Resources;
                request.CreateProposal(new AppointmentProposal(resources.DoctorId, resources.FacilityId, resources.RoomId,
                    candidate.Schedule.Start, candidate.Schedule.End, expiry, nurseId: resources.NurseId), band);
                writing = true;
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                committed = true;
                return new(ProposalGenerationOutcome.Created, "proposal_created", request.UpdatedAt);

                async Task<AppointmentProposalGenerationResult> FinishUnsuccessfulAsync(AppointmentProposalGenerationResult failure)
                {
                    request.RecordProposalDiagnostic(failure.Outcome == ProposalGenerationOutcome.NoSuitableCandidate
                        ? "no_suitable_candidate" : "scheduling_unavailable");
                    if (band == UrgencyBand.Urgent)
                        request.ReferToClinicalStaff("An urgent appointment slot could not be offered.");

                    writing = true;
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    await unitOfWork.CommitTransactionAsync(cancellationToken);
                    committed = true;
                    return band == UrgencyBand.Urgent
                        ? new(ProposalGenerationOutcome.Referred, "urgent_referred", request.UpdatedAt)
                        : failure;
                }
            }
            finally
            {
                if (!committed)
                {
                    await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new(ProposalGenerationOutcome.Canceled, "proposal_canceled");
        }
        catch (HospitalManagement.Domain.Common.DomainException)
        {
            return new(ProposalGenerationOutcome.ValidationFailed, "proposal_domain_validation_failed");
        }
        catch (Exception) when (writing)
        {
            return new(ProposalGenerationOutcome.PersistenceFailed, "proposal_write_not_confirmed");
        }
        catch (DbException)
        {
            return new(ProposalGenerationOutcome.PersistenceFailed, "proposal_storage_unavailable");
        }
    }

    private static DateTimeOffset CalculateExpiry(DateTimeOffset now, DateTimeOffset start, TimeSpan lifetime)
    {
        var deadline = now.Add(lifetime);
        return ProposalCandidateSearch.FloorToMicrosecond(deadline < start ? deadline : start);
    }
}
