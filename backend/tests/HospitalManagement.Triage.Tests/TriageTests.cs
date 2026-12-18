using System.Net;
using System.Text.Json;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Services;
using HospitalManagement.Application.Features.Triage;
using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Exceptions;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Domain.Patients.ValueObjects;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;
using HospitalManagement.Infrastructure.ExternalServices.Triage;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace HospitalManagement.Triage.Tests;

public sealed class TriageTests
{
    [Fact]
    public void RelationalModelUsesPostgresRowVersionAndRequiredAttemptSequence()
    {
        var options = new DbContextOptionsBuilder<HospitalManagementDbContext>()
            .UseNpgsql("Host=unused;Database=unused").Options;
        using var context = new HospitalManagementDbContext(options);
        var request = context.Model.FindEntityType(typeof(AppointmentRequest))!;
        var version = request.FindProperty("Version")!;
        Assert.True(version.IsConcurrencyToken);
        Assert.Contains("xmin", context.AppointmentRequests.Select(value => EF.Property<uint>(value, "Version")).ToQueryString());
        var assessment = context.Model.FindEntityType(typeof(TriageAssessment))!;
        Assert.True(assessment.FindProperty(nameof(TriageAssessment.PredictedDecision))!.IsNullable);
        var history = assessment.FindNavigation(nameof(TriageAssessment.DecisionHistory))!.TargetEntityType;
        Assert.True(assessment.FindProperty(nameof(TriageAssessment.AssessedAt))!.IsNullable);
        Assert.True(history.FindProperty("Decision")!.IsNullable);
        Assert.Equal("jsonb", history.FindProperty("Attempt")!.GetColumnType());
        Assert.Contains(history.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == "Sequence"));
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void EfTracksAppendedHistoryAsAnInsert()
    {
        var options = new DbContextOptionsBuilder<HospitalManagementDbContext>()
            .UseNpgsql("Host=unused;Database=unused").Options;
        using var context = new HospitalManagementDbContext(options);
        var assessment = new TriageAssessment(Guid.NewGuid(), TriageDecision.Routine);
        context.Attach(assessment);

        assessment.RecordDecision(TriageDecision.Soon);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, context.Entry(assessment.DecisionHistory.Single(entry => entry.Sequence == 2)).State);
    }

    [Fact]
    public async Task EmergencyMatchWithFreeTextRecordsReviewAndSkipsInference()
    {
        var store = new SyntheticStore(emergency: true, otherText: "synthetic text", synthetic: false);
        var result = await store.ProcessAsync();

        Assert.Equal("Referred", result.Status);
        Assert.Equal(0, store.PredictionCalls);
        var attempt = Assert.Single(store.Assessment!.DecisionHistory).Attempt!;
        Assert.Equal(UrgencyBand.Emergency, attempt.Band);
        Assert.True(attempt.RequiresFreeTextReview);
        Assert.Null(attempt.Input);
    }

    [Fact]
    public async Task DeterministicEmergencyStillRefersIfInferenceWouldFail()
    {
        var store = new SyntheticStore(emergency: true)
        {
            NextPrediction = new(null, "inference_network_error", true)
        };

        Assert.Equal("Referred", (await store.ProcessAsync()).Status);
        Assert.Equal(0, store.PredictionCalls);
        Assert.Equal("EmergencyReferral", store.PatientStatus().GetProperty("triageOutcome").GetString());
    }

    [Fact]
    public async Task UnchangedFreeTextDoesNotRetryPredictionOrAppendDuplicateAudit()
    {
        var store = new SyntheticStore(otherText: "synthetic text", synthetic: false);
        Assert.Equal("PendingManualTriage", (await store.ProcessAsync()).Status);
        Assert.Equal("PendingManualTriage", (await store.ProcessAsync()).Status);
        Assert.Equal(0, store.PredictionCalls);
        Assert.Single(store.Assessment!.DecisionHistory);
    }

    [Fact]
    public async Task StaleEmergencyResultDoesNotWriteAnAssessment()
    {
        var store = new SyntheticStore(emergency: true) { LockedVersion = 2 };
        Assert.Equal("AwaitingTriage", (await store.ProcessAsync()).Status);
        Assert.Null(store.Assessment);
        Assert.Equal(0, store.PredictionCalls);
    }

    [Fact]
    public async Task ATransientFailureCanBeRetriedAndPreservesHistory()
    {
        var store = new SyntheticStore { NextPrediction = new(null, "inference_timeout", true, true) };
        Assert.Equal("PendingManualTriage", (await store.ProcessAsync()).Status);
        store.NextPrediction = new(new("synthetic-model", "fixture-1", 61, 1), null, RequestSent: true);
        Assert.Equal("Referred", (await store.ProcessAsync()).Status);
        Assert.Equal(TriageDecision.ReferToClinicalStaff, store.Assessment!.PredictedDecision);
        Assert.Equal(2, store.Assessment.LatestSequence);
        Assert.Null(store.Assessment.DecisionHistory.Single(entry => entry.Sequence == 1).Decision);
    }

    [Theory]
    [InlineData(0, UrgencyBand.Routine, TriageDecision.Routine)]
    [InlineData(29.999999999999996, UrgencyBand.Routine, TriageDecision.Routine)]
    [InlineData(30, UrgencyBand.Soon, TriageDecision.Soon)]
    [InlineData(30.000000000000004, UrgencyBand.Soon, TriageDecision.Soon)]
    [InlineData(60.99999999999999, UrgencyBand.Soon, TriageDecision.Soon)]
    [InlineData(61, UrgencyBand.Urgent, TriageDecision.ReferToClinicalStaff)]
    [InlineData(61.00000000000001, UrgencyBand.Urgent, TriageDecision.ReferToClinicalStaff)]
    [InlineData(79.99999999999999, UrgencyBand.Urgent, TriageDecision.ReferToClinicalStaff)]
    [InlineData(80, UrgencyBand.Emergency, TriageDecision.ReferToClinicalStaff)]
    [InlineData(80.00000000000001, UrgencyBand.Emergency, TriageDecision.ReferToClinicalStaff)]
    [InlineData(100, UrgencyBand.Emergency, TriageDecision.ReferToClinicalStaff)]
    public void ScorePolicyReturnsApprovedBandAndDecision(double score, UrgencyBand expectedBand, TriageDecision expectedDecision)
    {
        var (band, decision) = TriageDecisionPolicy.Classify(score);
        Assert.Equal(expectedBand, band);
        Assert.Equal(expectedDecision, decision);
    }

    [Theory]
    [InlineData(0, UrgencyBand.Routine, TriageDecision.Routine)]
    [InlineData(30, UrgencyBand.Soon, TriageDecision.Soon)]
    public async Task RoutineAndSoonPersistAndExposeTheirBand(double score, UrgencyBand band, TriageDecision decision)
    {
        var store = new SyntheticStore { NextPrediction = Prediction(score) };
        Assert.Equal("Triaged", (await store.ProcessAsync()).Status);
        var assessment = store.Assessment!;
        var history = Assert.Single(assessment.DecisionHistory);
        var attempt = history.Attempt!;
        Assert.Equal(decision, history.Decision);
        Assert.Equal(decision, assessment.PredictedDecision);
        Assert.NotNull(assessment.AssessedAt);
        Assert.Equal(TriageAttemptOutcome.Decided, attempt.Outcome);
        Assert.Equal(TriageInferenceStatus.Success, attempt.InferenceStatus);
        Assert.Equal("score_policy_applied", attempt.Reason);
        Assert.Equal("2.0", attempt.PolicyVersion);
        Assert.Equal(score, attempt.Score);
        Assert.NotNull(attempt.CorrelationId);
        Assert.Equal(band, attempt.Band);

        var json = store.PatientStatus();
        Assert.Equal("Your appointment request has been processed.", json.GetProperty("triageMessage").GetString());
        Assert.Equal(decision.ToString(), json.GetProperty("triageOutcome").GetString());
        Assert.Equal(band.ToString(), json.GetProperty("urgencyBand").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("emergencyGuidance").ValueKind);

        await store.ProcessAsync();
        Assert.Equal(1, store.PredictionCalls);
        Assert.Single(assessment.DecisionHistory);
    }

    [Theory]
    [InlineData(61, UrgencyBand.Urgent)]
    [InlineData(80, UrgencyBand.Emergency)]
    [InlineData(100, UrgencyBand.Emergency)]
    public async Task ScoreBasedUrgencyExposesItsBandWithoutRewritingTheDecision(double score, UrgencyBand band)
    {
        var store = new SyntheticStore { NextPrediction = Prediction(score) };
        Assert.Equal(band == UrgencyBand.Urgent ? "Triaged" : "Referred", (await store.ProcessAsync()).Status);
        var history = Assert.Single(store.Assessment!.DecisionHistory);
        Assert.Equal(TriageDecision.ReferToClinicalStaff, history.Decision);
        Assert.Equal(TriageInferenceStatus.Success, history.Attempt!.InferenceStatus);
        Assert.Equal(band, history.Attempt.Band);
        Assert.False(history.Attempt.EmergencyMatched);

        var status = store.PatientStatus();
        Assert.Equal("ReferToClinicalStaff", status.GetProperty("triageOutcome").GetString());
        Assert.Equal(band.ToString(), status.GetProperty("urgencyBand").GetString());
        Assert.Equal(band == UrgencyBand.Urgent ? "Your appointment request has been processed." : "A member of staff will contact you.",
            status.GetProperty("triageMessage").GetString());
        Assert.Equal(JsonValueKind.Null, status.GetProperty("emergencyGuidance").ValueKind);
    }

    [Fact]
    public async Task RetryingVersion11PolicyBlockAppendsVersion20Decision()
    {
        var store = new SyntheticStore();
        var blocked = store.PolicyBlock() with { PolicyVersion = "1.1" };
        store.SeedPolicyBlock(blocked);
        var original = Assert.Single(store.Assessment!.DecisionHistory);

        Assert.Equal("Triaged", (await store.ProcessAsync()).Status);
        Assert.Equal(1, store.PredictionCalls);
        Assert.Same(original, store.Assessment!.DecisionHistory.Single(entry => entry.Sequence == 1));
        Assert.Equal(blocked, original.Attempt);
        Assert.Null(original.Decision);
        var current = store.Assessment.DecisionHistory.Single(entry => entry.Sequence == 2);
        Assert.Equal("2.0", current.Attempt!.PolicyVersion);
        Assert.Equal(UrgencyBand.Soon, current.Attempt.Band);
        Assert.Equal(TriageDecision.Soon, current.Decision);
    }

    [Fact]
    public async Task ReorderedMappedCodesDoNotRepeatInference()
    {
        var store = new SyntheticStore(additionalSymptom: true);
        var previous = store.PolicyBlock();
        var input = previous.Input!;
        store.SeedPolicyBlock(previous with { Input = input with { SymptomCodes = input.SymptomCodes.Reverse().ToArray() } });

        Assert.Equal("PendingManualTriage", (await store.ProcessAsync()).Status);
        Assert.Equal("Pending", store.PatientStatus().GetProperty("patientStage").GetString());

        Assert.Equal(0, store.PredictionCalls);
        Assert.Single(store.Assessment!.DecisionHistory);
    }

    [Theory]
    [InlineData("policy-id")]
    [InlineData("policy-version")]
    [InlineData("mapping-version")]
    [InlineData("emergency-version")]
    [InlineData("model-id")]
    [InlineData("model-version")]
    [InlineData("compatibility-evidence")]
    [InlineData("contract-version")]
    [InlineData("mapped-input")]
    [InlineData("missing-input")]
    [InlineData("incomplete-input")]
    public async Task ChangedPolicyBlockEvidenceAllowsReevaluation(string field)
    {
        var store = new SyntheticStore();
        var previous = store.PolicyBlock();
        var input = previous.Input!;
        store.SeedPolicyBlock(field switch
        {
            "policy-id" => previous with { PolicyId = "other-policy" },
            "policy-version" => previous with { PolicyVersion = "0" },
            "mapping-version" => previous with { MappingVersion = "old" },
            "emergency-version" => previous with { EmergencyPolicyVersion = "old" },
            "model-id" => previous with { ModelId = "old" },
            "model-version" => previous with { ModelVersion = "old" },
            "compatibility-evidence" => previous with { ModelCompatibilityEvidence = null },
            "contract-version" => previous with { ContractVersion = "old" },
            "mapped-input" => previous with { Input = input with { SymptomDurationDays = 1 } },
            "missing-input" => previous with { Input = null },
            "incomplete-input" => previous with { Input = input with { SymptomCodes = null! } },
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        });

        await store.ProcessAsync();

        Assert.Equal(1, store.PredictionCalls);
        Assert.Equal(2, store.Assessment!.DecisionHistory.Count);
    }

    [Theory]
    [InlineData(TriageDecision.Routine)]
    [InlineData(TriageDecision.Soon)]
    public void HistoricalTriagedStatusWithholdsAnActiveOutcome(TriageDecision decision)
    {
        var store = new SyntheticStore();
        store.SetHistoricalDecision(decision);
        var status = store.PatientStatus();

        Assert.Equal("Triaged", status.GetProperty("status").GetString());
        Assert.Equal("Your appointment request has been processed.", status.GetProperty("triageMessage").GetString());
        Assert.Equal(JsonValueKind.Null, status.GetProperty("triageOutcome").ValueKind);
        Assert.Equal(JsonValueKind.Null, status.GetProperty("urgencyBand").ValueKind);
        Assert.Equal(JsonValueKind.Null, status.GetProperty("emergencyGuidance").ValueKind);
        Assert.Equal(decision, store.Assessment!.PredictedDecision);
    }

    [Theory]
    [InlineData("legacy-policy-version", true)]
    [InlineData("outcome", false)]
    [InlineData("attempt-missing", false)]
    [InlineData("nonreferral-decision", false)]
    [InlineData("inference-used", false)]
    [InlineData("reason", false)]
    [InlineData("match", false)]
    [InlineData("band", false)]
    [InlineData("policy-id", false)]
    [InlineData("no-policy-version", false)]
    [InlineData("emergency-policy-version", false)]
    [InlineData("guidance", false)]
    [InlineData("superseded", false)]
    public async Task OnlyLatestVerifiedEmergencyEvidenceExposesGuidance(string evidence, bool publish)
    {
        var store = new SyntheticStore(emergency: true, synthetic: false);
        var response = await store.ProcessAsync();
        var initial = Assert.Single(store.Assessment!.DecisionHistory).Attempt!;
        Assert.Equal(initial.EmergencyGuidance, response.Message);
        var attempt = evidence switch
        {
            "legacy-policy-version" => initial with { PolicyVersion = "1.0" },
            "outcome" => initial with { Outcome = TriageAttemptOutcome.Blocked },
            "inference-used" => initial with { InferenceStatus = TriageInferenceStatus.Success },
            "reason" => initial with { Reason = "score_policy_applied" },
            "match" => initial with { EmergencyMatched = false },
            "band" => initial with { Band = null },
            "policy-id" => initial with { PolicyId = "other-policy" },
            "no-policy-version" => initial with { PolicyVersion = "" },
            "emergency-policy-version" => initial with { EmergencyPolicyVersion = null },
            "guidance" => initial with { EmergencyGuidance = "" },
            _ => initial
        };
        if (evidence == "attempt-missing")
            store.SetHistoricalDecision(TriageDecision.ReferToClinicalStaff);
        else if (evidence == "superseded")
            store.Assessment!.RecordDecision(TriageDecision.ReferToClinicalStaff);
        else if (evidence == "nonreferral-decision")
            store.SeedAttempt(attempt, TriageDecision.Routine);
        else
            store.SeedAttempt(attempt, evidence == "outcome" ? null : TriageDecision.ReferToClinicalStaff);

        var status = store.PatientStatus();
        var verified = publish || evidence == "guidance";
        Assert.Equal(verified ? "EmergencyReferral" : "ReferToClinicalStaff", status.GetProperty("triageOutcome").GetString());
        Assert.Equal(publish ? initial.EmergencyGuidance : null, status.GetProperty("emergencyGuidance").GetString());
        Assert.Equal(verified ? "Emergency" : null, status.GetProperty("urgencyBand").GetString());
        Assert.Equal("A member of staff will contact you.", status.GetProperty("triageMessage").GetString());
    }

    [Fact]
    public async Task SyntheticEmergencyGuidanceIsWithheldFromNewAndHistoricalPublicResponses()
    {
        var store = new SyntheticStore(emergency: true);
        var result = await store.ProcessAsync();
        var attempt = Assert.Single(store.Assessment!.DecisionHistory).Attempt!;
        Assert.Null(attempt.EmergencyGuidance);
        Assert.Equal("A member of staff will contact you.", result.Message);

        store.SeedAttempt(attempt with
        {
            MappingVersion = "fixture-1",
            EmergencyGuidance = FixtureOptions().EmergencyGuidance
        },
            TriageDecision.ReferToClinicalStaff);
        var status = store.PatientStatus();
        Assert.Equal("EmergencyReferral", status.GetProperty("triageOutcome").GetString());
        Assert.Equal("Emergency", status.GetProperty("urgencyBand").GetString());
        Assert.Equal(JsonValueKind.Null, status.GetProperty("emergencyGuidance").ValueKind);
        Assert.Equal("A member of staff will contact you.", (await store.ProcessAsync()).Message);
    }

    [Fact]
    public async Task StaleScoreResultDoesNotWriteAnAssessment()
    {
        var store = new SyntheticStore { LockedVersion = 2, NextPrediction = Prediction(100) };
        Assert.Equal("AwaitingTriage", (await store.ProcessAsync()).Status);
        Assert.Equal(1, store.PredictionCalls);
        Assert.Null(store.Assessment);
    }

    [Fact]
    public async Task HistoricalReferralDoesNotReclassifyItsStoredScore()
    {
        var store = new SyntheticStore { NextPrediction = Prediction(100) };
        await store.ProcessAsync();
        var decision = Assert.Single(store.Assessment!.DecisionHistory);
        store.SeedAttempt(decision.Attempt! with { PolicyVersion = "1.1", Band = null }, TriageDecision.ReferToClinicalStaff);

        var status = store.PatientStatus();
        Assert.Equal("ReferToClinicalStaff", status.GetProperty("triageOutcome").GetString());
        Assert.Equal(JsonValueKind.Null, status.GetProperty("urgencyBand").ValueKind);
        Assert.Equal(JsonValueKind.Null, status.GetProperty("emergencyGuidance").ValueKind);
        await store.ProcessAsync();
        Assert.Equal(1, store.PredictionCalls);
        Assert.Single(store.Assessment!.DecisionHistory);
    }

    [Theory]
    [InlineData(true, "UnderTriage")]
    [InlineData(false, "Submitted")]
    public void AwaitingTriageProjectsTheConfiguredQueueStage(bool enabled, string stage)
    {
        var status = new SyntheticStore().PatientStatus(triageEnabled: enabled);
        Assert.Equal("AwaitingTriage", status.GetProperty("status").GetString());
        Assert.Equal(stage, status.GetProperty("patientStage").GetString());
    }

    [Fact]
    public void ProposalStageRequiresAnUnexpiredPendingProposalAndAcceptanceIsNotConfirmation()
    {
        var store = new SyntheticStore();
        store.SetHistoricalDecision(TriageDecision.Routine);
        var now = DateTimeOffset.UtcNow;
        var proposal = FixtureProposal(now);
        store.Request.CreateProposal(proposal);

        Assert.Equal("AppointmentProposalAvailable", store.PatientStatus(now: now).GetProperty("patientStage").GetString());
        Assert.Equal(JsonValueKind.Null, store.PatientStatus(now: proposal.ExpiresAt).GetProperty("patientStage").ValueKind);

        store.Request.AcceptProposal();
        var accepted = store.PatientStatus();
        Assert.Equal("Accepted", accepted.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, accepted.GetProperty("patientStage").ValueKind);
    }

    [Theory]
    [InlineData(AppointmentRequestStatus.Triaged, TriageDecision.Routine, true)]
    [InlineData(AppointmentRequestStatus.Triaged, TriageDecision.Soon, true)]
    [InlineData(AppointmentRequestStatus.Triaged, null, false)]
    [InlineData(AppointmentRequestStatus.Triaged, TriageDecision.ReferToClinicalStaff, false)]
    [InlineData(AppointmentRequestStatus.AwaitingTriage, TriageDecision.Soon, false)]
    [InlineData(AppointmentRequestStatus.Referred, TriageDecision.Routine, false)]
    public void OrdinaryProposalRequiresTriagedAndAnEligibleDecision(
        AppointmentRequestStatus status, TriageDecision? decision, bool allowed) =>
        Assert.Equal(allowed, AppointmentRequestTransitionRule.CanCreateProposal(status, decision));

    [Fact]
    public void ReferredAggregateRejectsOrdinaryProposal()
    {
        var store = new SyntheticStore();
        store.SetHistoricalDecision(TriageDecision.ReferToClinicalStaff);
        Assert.Throws<AppointmentRequestDomainException>(() => store.Request.CreateProposal(FixtureProposal(DateTimeOffset.UtcNow)));
    }

    [Fact]
    public async Task StatusServiceChecksRoleAndOwnershipBeforeLoadingTriageHistory()
    {
        var store = new SyntheticStore { NextPrediction = Prediction(80) };
        await store.ProcessAsync();
        var historyReads = store.HistoryReads;
        Assert.Equal(AppointmentRequestOutcome.NotFound, await store.ReadStatusAsync(store.OtherAccountId));
        Assert.Equal(AppointmentRequestOutcome.Forbidden, await store.ReadStatusAsync(store.StaffAccountId));
        Assert.Equal(historyReads, store.HistoryReads);
        Assert.Equal(AppointmentRequestOutcome.Success, await store.ReadStatusAsync(store.AccountId));
        Assert.Equal(historyReads + 1, store.HistoryReads);
    }

    [Fact]
    public async Task ConfirmationStageRequiresAnOwnedAcceptedRequestAndPositiveConfirmationLookup()
    {
        var store = new SyntheticStore();
        store.SetHistoricalDecision(TriageDecision.Routine);
        store.Request.CreateProposal(FixtureProposal(DateTimeOffset.UtcNow));
        Assert.Equal("AppointmentProposalAvailable", (await store.GetStatusAsync(store.AccountId)).Value!.PatientStage);
        Assert.Equal(0, store.ConfirmationReads);
        store.Request.AcceptProposal();
        Assert.Equal(AppointmentRequestOutcome.NotFound, await store.ReadStatusAsync(store.OtherAccountId));
        Assert.Equal(0, store.ConfirmationReads);

        Assert.Null((await store.GetStatusAsync(store.AccountId)).Value!.PatientStage);
        store.HasConfirmation = true;
        var status = (await store.GetStatusAsync(store.AccountId)).Value!;
        Assert.Equal("Accepted", status.Status);
        Assert.Equal("AppointmentConfirmed", status.PatientStage);
        Assert.Equal(2, store.ConfirmationReads);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1)]
    [InlineData(100.01)]
    public void ScorePolicyRejectsInvalidValues(double score) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TriageDecisionPolicy.Classify(score));

    [Fact]
    public void EmergencyPolicyMatchesExactRules()
    {
        var policy = new EmergencySymptomPolicy(["synthetic-rule"], "Synthetic guidance");
        Assert.False(policy.EvaluateCatalogueRules(["synthetic-rule-extra"]).RequiresEmergencyHandling);
        Assert.True(policy.EvaluateCatalogueRules(["synthetic-rule"]).RequiresEmergencyHandling);
    }

    [Fact]
    public void FailedAttemptHasNoDecisionAndRemainsInHistory()
    {
        var assessment = new TriageAssessment(Guid.NewGuid());
        var failure = new TriageAttempt(
            TriageAttemptOutcome.Failed, TriageInferenceStatus.Failed, "inference_timeout", "demo", "1",
            "fixture-1", "1.0", Guid.NewGuid(), null, null, null, null, null, false, [], null,
            "No usable response.", [], null, false, true, "test-1", "fixture-evidence");
        assessment.RecordAttempt(failure, null);

        Assert.Null(assessment.PredictedDecision);
        Assert.Null(assessment.AssessedAt);
        assessment.RecordDecision(TriageDecision.Soon, "synthetic-1");
        Assert.Equal(2, assessment.LatestSequence);
        Assert.Equal(TriageDecision.Soon, assessment.PredictedDecision);
        Assert.Null(assessment.DecisionHistory.Single(entry => entry.Sequence == 1).Decision);
        Assert.Equal(failure, assessment.DecisionHistory.Single(entry => entry.Sequence == 1).Attempt);
    }

    [Theory]
    [InlineData(null, "not_provided")]
    [InlineData(AllergyReportStatus.Unknown, "unknown")]
    [InlineData(AllergyReportStatus.NoKnownAllergies, "no_known_allergies")]
    public async Task MapsPersistedNamesAndSendsOnlyThePythonContract(
        AllergyReportStatus? allergyStatus, string expectedAllergyStatus)
    {
        var request = FixtureRequest(Guid.NewGuid(), allergyStatus: allergyStatus);
        var input = Assert.IsType<TriageInputSnapshot>(new TriageInputMapper(FixtureOptions()).Map(request, 32).Input);
        Assert.Equal(allergyStatus, request.ClinicalContext.Selections.Allergies.Status);
        using var stub = new SyntheticPython();
        using var transport = new HttpClient(stub);
        var id = Guid.NewGuid();
        var result = await Client(transport).PredictAsync(new(id, "1.0", input, "synthetic-model", "fixture-1"), default);

        Assert.Equal(47.5, result.Prediction?.Score);
        Assert.True(result.RequestSent);
        using var document = JsonDocument.Parse(Assert.IsType<string>(stub.RequestBody));
        var root = document.RootElement;
        Assert.Equal(3, root.EnumerateObject().Count());
        Assert.Equal(id, root.GetProperty("request_id").GetGuid());
        Assert.Equal("1.0", root.GetProperty("contract_version").GetString());
        var features = root.GetProperty("features");
        Assert.Equal(9, features.EnumerateObject().Count());
        Assert.Equal("reason name", features.GetProperty("reason_for_visit_code")[0].GetString());
        Assert.Equal(expectedAllergyStatus, features.GetProperty("allergy_status")[0].GetString());
        Assert.Equal("symptom name", features.GetProperty("symptom_codes")[0].GetString());
        Assert.Equal("consultation", features.GetProperty("visit_type").GetString());
        Assert.Equal(0, features.GetProperty("allergies").GetArrayLength());
        Assert.Equal(0, features.GetProperty("chronic_conditions").GetArrayLength());
        Assert.Equal(0, features.GetProperty("current_medications").GetArrayLength());
    }

    [Fact]
    public void FreeTextSymptomsBlockInferenceAlongsideCatalogueSelections()
    {
        var options = FixtureOptions();
        options.SyntheticFixture = false;
        var mapper = new TriageInputMapper(options);
        var request = FixtureRequest(Guid.NewGuid(), "Synthetic free text");
        var (input, reason) = mapper.Map(request, 32);
        Assert.Null(input);
        Assert.Equal("free_text_symptoms_require_review", reason);
    }

    [Fact]
    public async Task SyntheticOtherAndCanonicalValuesAreRecordedWithFreshCorrelation()
    {
        var store = new SyntheticStore(otherText: "Synthetic free text", additionalSymptom: true);
        Assert.Equal("Triaged", (await store.ProcessAsync()).Status);
        var attempt = Assert.Single(store.Assessment!.DecisionHistory).Attempt!;
        Assert.Equal(new[] { "symptom name", "second symptom", "Synthetic free text" }, attempt.Input!.SymptomCodes);
        Assert.NotNull(attempt.CorrelationId);
        Assert.NotEqual(store.Request.Id, attempt.CorrelationId.Value);
        Assert.Equal(TriageInputMapper.InputVersion, attempt.MappingVersion);
    }

    [Fact]
    public void AgeChangesOnTheBirthday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        Assert.Equal(34, new PatientDemographics("Synthetic", "Patient", today.AddYears(-35).AddDays(1)).Age);
        Assert.Equal(35, new PatientDemographics("Synthetic", "Patient", today.AddYears(-35)).Age);
        Assert.Equal(35, new PatientDemographics("Synthetic", "Patient", today.AddYears(-35).AddDays(-1)).Age);
    }

    [Fact]
    public async Task UnreviewedModelNeverReceivesPredictionPayload()
    {
        using var stub = new SyntheticPython();
        using var transport = new HttpClient(stub);
        var result = await Client(transport).PredictAsync(new(Guid.NewGuid(), "1.0", FixtureInput(), "wrong", "fixture-1"), default);
        Assert.Equal("model_version_unreviewed", result.FailureCode);
        Assert.False(result.RequestSent);
        Assert.Null(stub.RequestBody);
    }

    [Fact]
    public async Task RejectsOutOfRangePrediction()
    {
        using var stub = new SyntheticPython(101);
        using var transport = new HttpClient(stub);
        var result = await Client(transport).PredictAsync(
            new(Guid.NewGuid(), "1.0", FixtureInput(), "synthetic-model", "fixture-1"), default);
        Assert.Equal("inference_invalid_response", result.FailureCode);
    }

    [Fact]
    public async Task RejectsPredictionWithDifferentCorrelationId()
    {
        using var stub = new SyntheticPython { WrongCorrelation = true };
        using var transport = new HttpClient(stub);
        var result = await Client(transport).PredictAsync(
            new(Guid.NewGuid(), "1.0", FixtureInput(), "synthetic-model", "fixture-1"), default);

        Assert.True(result.RequestSent);
        Assert.Null(result.Prediction);
        Assert.Equal("inference_invalid_response", result.FailureCode);
    }

    [Theory]
    [InlineData("", true, false, false, "inference_configuration_invalid")]
    [InlineData("not-a-url", true, false, false, "inference_configuration_invalid")]
    [InlineData("http://synthetic.test", false, false, false, "inference_model_not_ready")]
    [InlineData("http://synthetic.test", true, true, false, "inference_network_error")]
    [InlineData("http://synthetic.test", true, false, true, "inference_invalid_response")]
    public async Task InferenceClientReportsExpectedFailure(string baseUrl, bool loaded, bool unreachable,
        bool malformed, string expectedReason)
    {
        using var stub = new SyntheticPython { Loaded = loaded, Unreachable = unreachable, Malformed = malformed };
        using var transport = new HttpClient(stub);
        var result = await Client(transport, baseUrl: baseUrl).PredictAsync(
            new(Guid.NewGuid(), "1.0", FixtureInput(), "synthetic-model", "fixture-1"), default);

        Assert.Equal(expectedReason, result.FailureCode);
        Assert.Equal(malformed, result.RequestSent);
        Assert.Equal(malformed, stub.RequestBody is not null);
    }

    [Theory]
    [InlineData(false, true, "AwaitingTriage", null)]
    [InlineData(true, false, "PendingManualTriage", "clinical_configuration_unavailable")]
    public async Task ProcessingGatePreventsInferenceAndProposal(bool enabled, bool reviewed,
        string expectedStatus, string? expectedReason)
    {
        var store = new SyntheticStore(enabled: enabled, reviewed: reviewed);

        var result = await store.ProcessAsync();

        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(0, store.PredictionCalls);
        Assert.Null(store.Request.Proposal);
        if (expectedReason is null)
        {
            Assert.Null(store.Assessment);
        }
        else
        {
            var entry = Assert.Single(store.Assessment!.DecisionHistory);
            Assert.Null(entry.Decision);
            Assert.Equal(expectedReason, entry.Attempt!.Reason);
        }
    }

    [Fact]
    public async Task CallerCancellationIsNotReportedAsTimeout()
    {
        using var stub = new SyntheticPython(delay: true);
        using var transport = new HttpClient(stub);
        using var caller = new CancellationTokenSource();
        var call = Client(transport).PredictAsync(
            new(Guid.NewGuid(), "1.0", FixtureInput(), "synthetic-model", "fixture-1"), caller.Token);
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
    }

    [Fact]
    public async Task ConfiguredTimeoutIsRetryable()
    {
        using var stub = new SyntheticPython(delay: true);
        using var transport = new HttpClient(stub);
        var result = await Client(transport, seconds: 1).PredictAsync(
            new(Guid.NewGuid(), "1.0", FixtureInput(), "synthetic-model", "fixture-1"), default);
        Assert.Equal("inference_timeout", result.FailureCode);
        Assert.True(result.Retryable);
    }

    private static PythonInferenceClient Client(HttpClient client, int seconds = 5, string baseUrl = "http://synthetic.test") =>
        new(client, Options.Create(new PythonInferenceOptions { BaseUrl = baseUrl, TimeoutSeconds = seconds }),
            NullLogger<PythonInferenceClient>.Instance);

    private static InferenceResult Prediction(double score) =>
        new(new("synthetic-model", "fixture-1", score, 1), null, RequestSent: true);

    [Fact]
    public async Task RetryingFinalTriageAfterProposalDoesNotRunInferenceOrAddHistory()
    {
        var store = new SyntheticStore();
        Assert.Equal("Triaged", (await store.ProcessAsync()).Status);
        store.Request.CreateProposal(FixtureProposal(DateTimeOffset.UtcNow));

        var retry = await store.ProcessAsync();
        Assert.Equal("ProposalSent", retry.Status);
        Assert.Equal(1, store.PredictionCalls);
        Assert.Single(store.Assessment!.DecisionHistory);

        var status = (await store.GetStatusAsync(store.AccountId)).Value!;
        Assert.Equal("Soon", status.UrgencyBand);
        Assert.Equal("AppointmentProposalAvailable", status.PatientStage);
    }

    private static AppointmentProposal FixtureProposal(DateTimeOffset now) =>
        new(Guid.NewGuid(), Guid.NewGuid(), null, now.AddDays(2), now.AddDays(2).AddMinutes(30), now.AddDays(1));

    private static TriageInputSnapshot FixtureInput()
    {
        var (mapper, request) = Fixture();
        return Assert.IsType<TriageInputSnapshot>(mapper.Map(request, 32).Input);
    }

    private static (TriageInputMapper Mapper, AppointmentRequest Request) Fixture(string? symptomsOther = null)
    {
        var mapper = new TriageInputMapper(FixtureOptions());
        Assert.True(mapper.HasRequiredConfiguration);
        return (mapper, FixtureRequest(Guid.NewGuid(), symptomsOther));
    }

    private static readonly Guid AdditionalSymptomId = Guid.Parse("c96bba34-2ae6-49d1-95d5-036c6cbf7114");

    private static AppointmentRequest FixtureRequest(Guid patientId, string? symptomsOther = null,
        bool emergency = false, bool additionalSymptom = false,
        AllergyReportStatus? allergyStatus = AllergyReportStatus.NoKnownAllergies)
    {
        var reason = new ClinicalOptionSnapshot(Guid.Parse("c96bba34-2ae6-49d1-95d5-036c6cbf7111"), "reason name", "Reason");
        var symptomId = emergency ? "c96bba34-2ae6-49d1-95d5-036c6cbf7113" : "c96bba34-2ae6-49d1-95d5-036c6cbf7112";
        var symptom = new ClinicalOptionSnapshot(Guid.Parse(symptomId), "symptom name", "Symptom");
        ClinicalOptionSnapshot[] symptoms = additionalSymptom
            ? [symptom, new(AdditionalSymptomId, "second symptom", "Second symptom")]
            : [symptom];
        var empty = new ClinicalSelection([], null);
        return new AppointmentRequest(patientId,
            new VisitDetails(new VisitSelections(new([reason], null), new(symptoms, symptomsOther)), 5, null, VisitType.Consultation),
            new ClinicalContext(new ClinicalContextSelections(empty, empty, new AllergyReport(allergyStatus, empty))),
            new AppointmentPreferences(preferredFacilityId: Guid.NewGuid(), preferredDoctorId: Guid.NewGuid(),
                department: "General Medicine"), TriageConsent.Granted());
    }

    private static TriageOptions FixtureOptions()
    {
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("Fixtures/triage.synthetic.json").Build();
        return configuration.GetSection("Triage").Get<TriageOptions>()!;
    }

    private sealed class SyntheticStore : IAuthRepository, IPatientProfileRepository, IAppointmentRequestRepository,
        IAppointmentConfirmationRepository,
        ITriageAssessmentRepository, IUnitOfWork, IClinicalInferenceClient
    {
        private readonly UserAccount _account;
        private readonly Patient _patient;
        private readonly UserAccount _otherAccount;
        private readonly Patient _otherPatient;
        private readonly UserAccount _staffAccount;
        private readonly AppointmentRequest _request;
        private readonly TriageOptions _options;
        private bool _inTransaction;

        public SyntheticStore(bool emergency = false, string? otherText = null, bool additionalSymptom = false,
            bool synthetic = true, bool enabled = true, bool reviewed = true)
        {
            _account = new(new EmailAddress("fixture@example.test"), new PasswordHash("fixture"), UserRole.Patient);
            _patient = new(_account.Id, new PatientDemographics("Synthetic", "Patient", new DateOnly(1990, 1, 1)),
                new ContactInformation(_account.Email, new PhoneNumber("+15555550101"), null));
            _otherAccount = new(new EmailAddress("other-fixture@example.test"), new PasswordHash("fixture"), UserRole.Patient);
            _otherPatient = new(_otherAccount.Id, _patient.Demographics, _patient.ContactInformation);
            _staffAccount = new(new EmailAddress("staff-fixture@example.test"), new PasswordHash("fixture"), UserRole.StaffMember);
            _request = FixtureRequest(_patient.Id, otherText, emergency, additionalSymptom);
            _options = FixtureOptions();
            _options.Enabled = enabled;
            if (!synthetic)
            {
                _options.SyntheticFixture = false;
                _options.EmergencyPolicyVersion = "approved-emergency-test";
                _options.ModelCompatibilityEvidence = "approved-model-review-test";
                _options.EmergencyGuidance = "Test-only stand-in for persisted approved guidance.";
            }
            if (!reviewed)
                _options.EmergencyPolicyVersion = null;
            _request.Submit();
            _request.StartValidation();
            _request.RecordValidationOutcome(true);
        }

        public uint LockedVersion { get; init; } = 1;
        public int PredictionCalls { get; private set; }
        public int HistoryReads { get; private set; }
        public int ConfirmationReads { get; private set; }
        public bool HasConfirmation { get; set; }
        public TriageAssessment? Assessment { get; private set; }
        public AppointmentRequest Request => _request;
        public Guid AccountId => _account.Id;
        public Guid OtherAccountId => _otherAccount.Id;
        public Guid StaffAccountId => _staffAccount.Id;
        public InferenceResult NextPrediction { get; set; } = Prediction(40);

        public Task<IReadOnlyList<AppointmentRequest>> ListPendingProposalsAsync(Guid facilityId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AppointmentRequest>>([]);

        public Task<TriageResponse> ProcessAsync() =>
            new ProcessTriageService(this, this, this, this, this, this, _options)
                .ProcessAsync(_account.Id, _request.Id, default);

        public async Task<AppointmentRequestOutcome> ReadStatusAsync(Guid accountId) =>
            (await GetStatusAsync(accountId)).Outcome;

        public Task<AppointmentRequestResult<AppointmentRequestStatusResponse>> GetStatusAsync(Guid accountId)
        {
            var service = new AppointmentRequestService(this, this, this, null!, null!, null!, null!, this, this,
                _options, new AppointmentRequestOptions(null), this);
            return service.GetStatusAsync(accountId, _request.Id, default);
        }

        public Task<HospitalManagement.Domain.Appointments.Aggregates.Appointment?> FindLinkedAsync(
            Guid requestId, CancellationToken cancellationToken)
        {
            Assert.Equal(_request.Id, requestId);
            ConfirmationReads++;
            if (!HasConfirmation)
                return Task.FromResult<HospitalManagement.Domain.Appointments.Aggregates.Appointment?>(null);

            var offer = _request.Proposal!;
            var appointment = new HospitalManagement.Domain.Appointments.Aggregates.Appointment(_patient.Id,
                offer.DoctorId, offer.FacilityId, offer.RoomId, new(offer.Start, offer.End), "Fixture", VisitType.Consultation, requestId, offer.NurseId);
            appointment.Confirm();
            return Task.FromResult<HospitalManagement.Domain.Appointments.Aggregates.Appointment?>(appointment);
        }

        public Task<HospitalManagement.Domain.Appointments.Aggregates.Appointment?> FindOwnedAppointmentAsync(
            Guid patientId, Guid appointmentId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<HospitalManagement.Domain.Appointments.Aggregates.Appointment?> FindOwnedAppointmentForUpdateAsync(
            Guid patientId, Guid appointmentId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProposalSlotSummary> ReadSlotAsync(Guid facilityId, Guid? doctorId, Guid? nurseId, Guid? roomId,
            DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken) =>
            Task.FromResult(new ProposalSlotSummary("Facility", "Doctor", null, null, "Etc/UTC", start, end));

        public Task<AppointmentProposalResponse?> RecoverConfirmationAsync(Guid patientId, Guid requestId,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public TriageAttempt PolicyBlock()
        {
            var input = Assert.IsType<TriageInputSnapshot>(new TriageInputMapper(_options)
                .Map(_request, _patient.Demographics.Age).Input);
            return new(TriageAttemptOutcome.Blocked, TriageInferenceStatus.Success, "score_policy_blocked",
                TriageDecisionPolicy.Id, TriageDecisionPolicy.Version, TriageInputMapper.InputVersion, "1.0",
                Guid.NewGuid(), input, _options.ModelId, _options.ModelVersion, 40, 1, false, [], null,
                "Synthetic policy blocker.", [], null, false, false,
                _options.EmergencyPolicyVersion, _options.ModelCompatibilityEvidence);
        }

        public void SeedPolicyBlock(TriageAttempt attempt)
        {
            _request.MarkTriageUnavailable(attempt.Reason);
            SeedAttempt(attempt);
        }

        public void SeedAttempt(TriageAttempt attempt, TriageDecision? decision = null)
        {
            var assessment = new TriageAssessment(_request.Id);
            assessment.RecordAttempt(attempt, decision);
            Assessment = assessment;
        }

        public void SetHistoricalDecision(TriageDecision decision)
        {
            if (_request.Status != AppointmentRequestStatus.Referred)
                _request.RecordTriageDecision(decision);
            Assessment = new TriageAssessment(_request.Id, decision);
        }

        public JsonElement PatientStatus(bool triageEnabled = true, DateTimeOffset? now = null)
        {
            var status = PatientTriageStatus.ToResponse(_request, Assessment, triageEnabled, now ?? DateTimeOffset.UtcNow);
            var json = JsonSerializer.SerializeToElement(status, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.Equal(new[] { "createdAt", "emergencyGuidance", "patientStage", "requestId", "status", "submittedAt",
                "triageMessage", "triageOutcome", "updatedAt", "urgencyBand" },
                json.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
            return json;
        }

        public Task<UserAccount?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<UserAccount?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult(new[] { _account, _otherAccount, _staffAccount }.SingleOrDefault(account => account.Id == accountId));
        public Task<Patient?> FindByUserAccountIdAsync(Guid accountId, CancellationToken cancellationToken) =>
            Task.FromResult(new[] { _patient, _otherPatient }.SingleOrDefault(patient => patient.UserAccountId == accountId));
        public void Add(AppointmentRequest request) => throw new NotSupportedException();
        public void Add(TriageAssessment assessment) => Assessment = assessment;
        public Task<IReadOnlyList<AppointmentRequest>> ListOwnedAsync(Guid patientId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AppointmentRequest?> FindOwnedAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
            Task.FromResult(patientId == _request.PatientId && requestId == _request.Id ? _request : null);
        public Task<uint?> FindOwnedVersionAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
            Task.FromResult<uint?>(_inTransaction ? LockedVersion : 1);
        public Task<AppointmentRequest?> FindOwnedForUpdateAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken)
        {
            Assert.True(_inTransaction);
            return Task.FromResult<AppointmentRequest?>(_request);
        }
        public Task<TriageAssessment?> FindAsync(Guid requestId, bool forUpdate, CancellationToken cancellationToken)
        {
            HistoryReads++;
            return Task.FromResult(Assessment);
        }
        public Task<InferenceResult> PredictAsync(InferenceRequest request, CancellationToken cancellationToken)
        {
            Assert.False(_inTransaction);
            PredictionCalls++;
            return Task.FromResult(NextPrediction);
        }
        public Task BeginTransactionAsync(CancellationToken cancellationToken)
        {
            Assert.False(_inTransaction);
            _inTransaction = true;
            return Task.CompletedTask;
        }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            Assert.True(_inTransaction);
            return Task.FromResult(1);
        }
        public Task CommitTransactionAsync(CancellationToken cancellationToken)
        {
            Assert.True(_inTransaction);
            _inTransaction = false;
            return Task.CompletedTask;
        }
        public Task RollbackTransactionAsync(CancellationToken cancellationToken)
        {
            _inTransaction = false;
            return Task.CompletedTask;
        }
    }

    private sealed class SyntheticPython(double score = 47.5, bool delay = false) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }
        public bool Loaded { get; init; } = true;
        public bool Unreachable { get; init; }
        public bool Malformed { get; init; }
        public bool WrongCorrelation { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Unreachable) throw new HttpRequestException("Synthetic connection failure.");
            if (delay) await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            if (request.Method == HttpMethod.Get)
            {
                Assert.Equal("/v1/models", request.RequestUri?.AbsolutePath);
                return Reply(new[] { new { model_id = "synthetic-model", model_version = "fixture-1",
                    contract_version = "1.0", loaded = Loaded, target = "urgency_score" } });
            }

            Assert.Equal("/v1/triage/predict", request.RequestUri?.AbsolutePath);
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (Malformed)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{", System.Text.Encoding.UTF8, "application/json")
                };
            using var json = JsonDocument.Parse(RequestBody);
            var correlation = WrongCorrelation ? Guid.NewGuid() : json.RootElement.GetProperty("request_id").GetGuid();
            return Reply(new { request_id = correlation, urgency_score = score,
                model_id = "synthetic-model", model_version = "fixture-1", inference_status = "success", latency_ms = 1.0 });
        }

        private static HttpResponseMessage Reply(object body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json")
        };
    }
}
