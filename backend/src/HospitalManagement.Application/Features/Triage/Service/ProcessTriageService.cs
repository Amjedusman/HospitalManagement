using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.Triage.Entities;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.Triage.Services;

internal sealed class ProcessTriageService(
    IAuthRepository accounts, IPatientProfileRepository patients, IAppointmentRequestRepository requests,
    ITriageAssessmentRepository assessments, IUnitOfWork unitOfWork, IClinicalInferenceClient inference,
    TriageOptions options) : IProcessTriageService
{
    private const string ContractVersion = "1.0";
    private const string ScorePolicyBlocked = "score_policy_blocked";

    public async Task<TriageResponse> ProcessAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Patient })
            return new(TriageResponseOutcome.Forbidden, requestId);

        var patient = await patients.FindByUserAccountIdAsync(accountId, cancellationToken);
        if (patient is null) return new(TriageResponseOutcome.NotFound, requestId);

        var version = await requests.FindOwnedVersionAsync(patient.Id, requestId, cancellationToken);
        var request = await requests.FindOwnedAsync(patient.Id, requestId, cancellationToken);
        if (version is null || request is null) return new(TriageResponseOutcome.NotFound, requestId);

        if (request.Status is AppointmentRequestStatus.Referred or AppointmentRequestStatus.Triaged ||
            request.TriagedAt.HasValue || request.LatestTriageDecision.HasValue)
            return Current(request, PatientTriageStatus.LatestEntry(
                await assessments.FindAsync(requestId, forUpdate: false, cancellationToken)));
        if (!IsEligible(request)) return new(TriageResponseOutcome.Ineligible, requestId);
        if (!options.Enabled) return Current(request, null);

        var assessment = await assessments.FindAsync(requestId, forUpdate: false, cancellationToken);
        var latest = PatientTriageStatus.LatestEntry(assessment);
        if (latest is { Decision: not null })
            return Current(request, latest);

        var (attempt, decision) = await EvaluateAsync(request, patient.Demographics.Age, latest?.Attempt, cancellationToken);
        if (attempt is null) return Current(request, latest);

        return await PersistAsync(request, version.Value, assessment?.LatestSequence ?? 0,
            attempt with { EvaluatedAt = DateTimeOffset.UtcNow }, decision, cancellationToken);
    }

    private async Task<(TriageAttempt? Attempt, TriageDecision? Decision)> EvaluateAsync(
        AppointmentRequest request, int age, TriageAttempt? latest, CancellationToken cancellationToken)
    {
        var symptoms = request.VisitDetails.Selections.Symptoms;
        var review = symptoms.OtherText is not null;
        var result = new TriageAttempt(TriageAttemptOutcome.Blocked, TriageInferenceStatus.NotAttempted,
            "clinical_configuration_unavailable", TriageDecisionPolicy.Id, TriageDecisionPolicy.Version,
            options.MappingVersion, ContractVersion, null, null, null, null, null, null, null, [], null,
            "Clinical configuration is unavailable.", review ? ["free_text_symptoms_require_review"] : [], null,
            review, false, options.EmergencyPolicyVersion, options.ModelCompatibilityEvidence);

        var mapper = new TriageInputMapper(options);
        if (!mapper.HasReviewedConfiguration)
            return (SameBlock(latest, result) ? null : result, null);

        var emergencyPolicy = new EmergencySymptomPolicy(options.EmergencyRules.Select(rule => rule.RuleId),
            options.EmergencyGuidance!);
        var selectedRuleIds = options.EmergencyRules.Where(rule =>
            symptoms.Options.Any(option => option.Id == rule.CatalogueId)).Select(rule => rule.RuleId).ToArray();
        var emergency = emergencyPolicy.EvaluateCatalogueRules(selectedRuleIds);
        result = result with { EmergencyMatched = emergency.RequiresEmergencyHandling };
        if (emergency.RequiresEmergencyHandling)
            return (result with
            {
                Outcome = TriageAttemptOutcome.Decided, Reason = PatientTriageStatus.EmergencyMatchReason,
                MatchedRules = emergency.MatchedSymptoms.ToArray(), Band = UrgencyBand.Emergency,
                Explanation = "An approved symptom catalogue rule matched.",
                EmergencyGuidance = options.SyntheticFixture ? null : emergency.Guidance
            }, TriageDecision.ReferToClinicalStaff);

        var (input, blockReason) = mapper.Map(request, age);
        if (input is null)
        {
            result = result with { Reason = blockReason!, Explanation = "Clinical input requires review before inference." };
            return (SameBlock(latest, result) ? null : result, null);
        }

        if (latest?.Reason == "model_version_unreviewed" && latest.MappingVersion == options.MappingVersion &&
            latest.ModelCompatibilityEvidence == options.ModelCompatibilityEvidence)
            return (null, null);

        if (SamePolicyBlock(latest, input))
            return (null, null);

        var correlationId = Guid.NewGuid();
        var prediction = await inference.PredictAsync(
            new InferenceRequest(correlationId, ContractVersion, input, options.ModelId!, options.ModelVersion!), cancellationToken);
        if (prediction.Prediction is not { } score)
        {
            var blocked = prediction.FailureCode is "inference_configuration_invalid" or "model_version_unreviewed";
            result = result with
            {
                Outcome = blocked ? TriageAttemptOutcome.Blocked : TriageAttemptOutcome.Failed,
                InferenceStatus = blocked ? TriageInferenceStatus.NotAttempted : TriageInferenceStatus.Failed,
                CorrelationId = prediction.RequestSent ? correlationId : null,
                Input = input, Reason = prediction.FailureCode ?? "inference_failed",
                Explanation = "A usable inference response was not available.", Retryable = prediction.Retryable
            };
            return (SameBlock(latest, result) ? null : result, null);
        }

        if (score.ModelId != options.ModelId || score.ModelVersion != options.ModelVersion)
        {
            result = result with
            {
                CorrelationId = correlationId, Input = input, InferenceStatus = TriageInferenceStatus.Success,
                Reason = "model_version_unreviewed", ModelId = score.ModelId, ModelVersion = score.ModelVersion,
                Score = score.Score, LatencyMs = score.LatencyMs,
                Explanation = "The responding model version has no matching compatibility review."
            };
            return (SameBlock(latest, result) ? null : result, null);
        }

        var (band, decision) = TriageDecisionPolicy.Classify(score.Score);
        return (result with
        {
            Outcome = TriageAttemptOutcome.Decided,
            InferenceStatus = TriageInferenceStatus.Success,
            CorrelationId = correlationId, Input = input, ModelId = score.ModelId,
            ModelVersion = score.ModelVersion, Score = score.Score, LatencyMs = score.LatencyMs,
            Band = band,
            Reason = PatientTriageStatus.ScoreDecisionReason,
            Explanation = "The approved score policy determined the workflow outcome.",
            Factors = ["model_urgency_score"]
        }, decision);
    }

    private async Task<TriageResponse> PersistAsync(
        AppointmentRequest original, uint version, int sequence, TriageAttempt attempt, TriageDecision? decision,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            var request = await requests.FindOwnedForUpdateAsync(original.PatientId, original.Id, cancellationToken);
            if (request is null) return new(TriageResponseOutcome.NotFound, original.Id);

            var currentVersion = await requests.FindOwnedVersionAsync(original.PatientId, original.Id, cancellationToken);
            var assessment = await assessments.FindAsync(request.Id, forUpdate: true, cancellationToken);
            if (!IsEligible(request) || currentVersion != version || (assessment?.LatestSequence ?? 0) != sequence)
                return Current(request, PatientTriageStatus.LatestEntry(assessment));

            if (assessment is null)
            {
                assessment = new TriageAssessment(request.Id);
                assessments.Add(assessment);
            }

            if (request.TriageStartedAt is null) request.StartTriage();
            assessment.RecordAttempt(attempt, decision);
            if (decision is { } value) request.RecordTriageDecision(value, attempt.ModelVersion);
            else request.MarkTriageUnavailable(attempt.Reason);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            committed = true;
            return Current(request, PatientTriageStatus.LatestEntry(assessment));
        }
        catch (TriageWriteConflictException)
        {
            await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            var current = await requests.FindOwnedAsync(original.PatientId, original.Id, cancellationToken);
            var assessment = await assessments.FindAsync(original.Id, forUpdate: false, cancellationToken);
            return current is null ? new(TriageResponseOutcome.NotFound, original.Id)
                : Current(current, PatientTriageStatus.LatestEntry(assessment));
        }
        finally
        {
            if (!committed) await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
    }

    private static bool IsEligible(AppointmentRequest request) =>
        (request.Status is AppointmentRequestStatus.AwaitingTriage or AppointmentRequestStatus.PendingManualTriage) &&
        request.SubmittedAt.HasValue && request.ValidationFailureReason is null &&
        request.TriageConsent is { IsGranted: true, GrantedAt: not null } && request.TriagedAt is null;

    private static bool SameBlock(TriageAttempt? latest, TriageAttempt next) =>
        latest is { Retryable: false } && !next.Retryable && latest.Reason == next.Reason &&
        latest.MappingVersion == next.MappingVersion && latest.EmergencyPolicyVersion == next.EmergencyPolicyVersion &&
        latest.ModelCompatibilityEvidence == next.ModelCompatibilityEvidence &&
        latest.RequiresFreeTextReview == next.RequiresFreeTextReview;

    private bool SamePolicyBlock(TriageAttempt? latest, TriageInputSnapshot input) =>
        latest is
        {
            Outcome: TriageAttemptOutcome.Blocked,
            InferenceStatus: TriageInferenceStatus.Success,
            Reason: ScorePolicyBlocked,
            PolicyId: TriageDecisionPolicy.Id,
            PolicyVersion: TriageDecisionPolicy.Version,
            ContractVersion: ContractVersion,
            Input: { } savedInput
        } &&
        latest.MappingVersion == options.MappingVersion &&
        latest.EmergencyPolicyVersion == options.EmergencyPolicyVersion &&
        latest.ModelId == options.ModelId &&
        latest.ModelVersion == options.ModelVersion &&
        latest.ModelCompatibilityEvidence == options.ModelCompatibilityEvidence &&
        TriageInputMapper.SameMappedInput(savedInput, input);

    private static TriageResponse Current(AppointmentRequest request, TriageDecisionHistory? latest)
    {
        var (_, message, guidance, _) = PatientTriageStatus.Describe(request.Status, latest);
        return new(TriageResponseOutcome.Current, request.Id, request.Status.ToString(), guidance ?? message, request.UpdatedAt);
    }
}
