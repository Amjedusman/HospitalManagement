using System.Globalization;
using System.Data.Common;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class AppointmentProposalService(
    IAuthRepository accounts,
    IPatientProfileRepository patients,
    IAppointmentRequestRepository requests,
    ITriageAssessmentRepository assessments,
    IUnitOfWork unitOfWork,
    ProposalCandidateSearch search,
    AppointmentProposalOptions options,
    TimeProvider clock) : IAppointmentProposalService
{
    public async Task<AppointmentProposalGenerationResult> GenerateAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken)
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

                if (!AppointmentRequestTransitionRule.CanCreateProposal(request.Status, request.LatestTriageDecision))
                {
                    return new(ProposalGenerationOutcome.Ineligible, "request_not_eligible");
                }

                var assessment = await assessments.FindAsync(request.Id, forUpdate: false, cancellationToken);
                var latest = assessment?.DecisionHistory.MaxBy(entry => entry.Sequence);
                if (latest is not { Decision: { } decision, Attempt:
                    { Outcome: TriageAttemptOutcome.Decided, InferenceStatus: TriageInferenceStatus.Success,
                        EmergencyMatched: false, Band: { } band } attempt } ||
                    attempt.PolicyId != TriageDecisionPolicy.Id || string.IsNullOrWhiteSpace(attempt.PolicyVersion) ||
                    attempt.Reason != PatientTriageStatus.ScoreDecisionReason ||
                    decision != request.LatestTriageDecision ||
                    band is not (UrgencyBand.Routine or UrgencyBand.Soon) ||
                    decision != TriageDecisionPolicy.DecisionForBand(band))
                {
                    return new(ProposalGenerationOutcome.ValidationFailed, "triage_outcome_not_verifiable");
                }

                if (request.VisitDetails.VisitType is not { } visitType)
                {
                    return new(ProposalGenerationOutcome.ValidationFailed, "visit_type_missing");
                }

                if (!TryReadPolicy(visitType, out var requirements, out var duration, out var lifetime))
                {
                    return new(ProposalGenerationOutcome.ConfigurationInvalid, "proposal_policy_invalid");
                }

                var result = await search.FindAsync(patient.Id, request.AppointmentPreferences, band, requirements!,
                    duration, cancellationToken);
                if (result.Candidate is not { } candidate)
                {
                    return new(result.Outcome, result.ReasonCode);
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
                        return new(result.Outcome, result.ReasonCode);
                    }

                    candidate = refreshed;
                    createdAt = clock.GetUtcNow();
                    expiry = CalculateExpiry(createdAt, candidate.Schedule.Start, lifetime);
                    if (expiry <= createdAt)
                    {
                        return new(ProposalGenerationOutcome.ValidationFailed, "candidate_elapsed");
                    }
                }

                var resources = candidate.Resources;
                request.CreateProposal(new AppointmentProposal(resources.DoctorId, resources.FacilityId, resources.RoomId,
                    candidate.Schedule.Start, candidate.Schedule.End, expiry, nurseId: resources.NurseId));
                writing = true;
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                committed = true;
                return new(ProposalGenerationOutcome.Created, "proposal_created", request.UpdatedAt);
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

    private bool TryReadPolicy(VisitType visitType, out VisitSchedulingRequirements? requirements,
        out TimeSpan duration, out TimeSpan lifetime)
    {
        requirements = null;
        duration = default;
        lifetime = default;
        if (!Enum.IsDefined(visitType) ||
            !int.TryParse(options.LifetimeMinutes, NumberStyles.None, CultureInfo.InvariantCulture, out var lifetimeMinutes) ||
            lifetimeMinutes <= 0 ||
            !options.VisitTypes.TryGetValue(visitType.ToString(), out var policy) || policy is null ||
            !int.TryParse(policy.DurationMinutes, NumberStyles.None, CultureInfo.InvariantCulture, out var durationMinutes) ||
            durationMinutes <= 0 || !bool.TryParse(policy.RequiresNurse, out var nurse) ||
            !bool.TryParse(policy.RequiresRoom, out var room) ||
            (policy.DoctorSpecialty is not null && string.IsNullOrWhiteSpace(policy.DoctorSpecialty)) ||
            (policy.NurseSpecialty is not null && (!nurse || string.IsNullOrWhiteSpace(policy.NurseSpecialty))))
        {
            return false;
        }

        RoomType? roomType = null;
        if (policy.RoomType is { } type)
        {
            if (!room || !Enum.GetNames<RoomType>().Contains(type, StringComparer.OrdinalIgnoreCase) ||
                !Enum.TryParse<RoomType>(type, ignoreCase: true, out var parsed))
            {
                return false;
            }

            roomType = parsed;
        }

        duration = TimeSpan.FromMinutes(durationMinutes);
        lifetime = TimeSpan.FromMinutes(lifetimeMinutes);
        requirements = new(visitType, nurse, room, policy.DoctorSpecialty?.Trim(), policy.NurseSpecialty?.Trim(), roomType);
        return true;
    }
}
