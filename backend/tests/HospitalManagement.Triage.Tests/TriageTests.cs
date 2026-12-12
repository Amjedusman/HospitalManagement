using System.Net;
using System.Text.Json;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Triage;
using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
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
        var store = new SyntheticStore(emergency: true, otherText: "synthetic text");
        var result = await store.ProcessAsync();

        Assert.Equal("Referred", result.Status);
        Assert.Equal(0, store.PredictionCalls);
        var attempt = Assert.Single(store.Assessment!.DecisionHistory).Attempt!;
        Assert.Equal(UrgencyBand.Emergency, attempt.Band);
        Assert.True(attempt.RequiresFreeTextReview);
        Assert.Null(attempt.Input);
    }

    [Fact]
    public async Task UnchangedFreeTextDoesNotRetryPredictionOrAppendDuplicateAudit()
    {
        var store = new SyntheticStore(otherText: "synthetic text");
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
        store.NextPrediction = new(new("synthetic-model", "fixture-1", 30, 1), null, RequestSent: true);
        Assert.Equal("Triaged", (await store.ProcessAsync()).Status);
        Assert.Equal(TriageDecision.Soon, store.Assessment!.PredictedDecision);
        Assert.Equal(2, store.Assessment.LatestSequence);
        Assert.Null(store.Assessment.DecisionHistory.Single(entry => entry.Sequence == 1).Decision);
    }

    [Theory]
    [InlineData(0, TriageDecision.Routine)]
    [InlineData(29.9999, TriageDecision.Routine)]
    [InlineData(30, TriageDecision.Soon)]
    [InlineData(30.5, TriageDecision.Soon)]
    [InlineData(60.9999, TriageDecision.Soon)]
    [InlineData(61, TriageDecision.ReferToClinicalStaff)]
    [InlineData(100, TriageDecision.ReferToClinicalStaff)]
    public void ScorePolicyClassifiesEveryApprovedInterval(double score, TriageDecision expected) =>
        Assert.Equal(expected, TriageDecisionPolicy.Classify(score));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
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

    [Fact]
    public async Task MapsPersistedIdsAndSendsOnlyThePythonContract()
    {
        var input = FixtureInput();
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
        Assert.Equal("fixture_reason", features.GetProperty("reason_for_visit_code")[0].GetString());
        Assert.Equal("fixture_no_known", features.GetProperty("allergy_status")[0].GetString());
        Assert.Equal("fixture_symptom", features.GetProperty("symptom_codes")[0].GetString());
    }

    [Fact]
    public void FreeTextSymptomsBlockInferenceAlongsideCatalogueSelections()
    {
        var (mapper, request) = Fixture("Synthetic free text");
        var (input, reason) = mapper.Map(request, 32);
        Assert.Null(input);
        Assert.Equal("free_text_symptoms_require_review", reason);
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

    private static PythonInferenceClient Client(HttpClient client, int seconds = 5) =>
        new(client, Options.Create(new PythonInferenceOptions { BaseUrl = "http://synthetic.test", TimeoutSeconds = seconds }),
            NullLogger<PythonInferenceClient>.Instance);

    private static TriageInputSnapshot FixtureInput()
    {
        var (mapper, request) = Fixture();
        return Assert.IsType<TriageInputSnapshot>(mapper.Map(request, 32).Input);
    }

    private static (TriageInputMapper Mapper, AppointmentRequest Request) Fixture(string? symptomsOther = null)
    {
        var mapper = new TriageInputMapper(FixtureOptions());
        Assert.True(mapper.HasReviewedConfiguration);
        return (mapper, FixtureRequest(Guid.NewGuid(), symptomsOther));
    }

    private static AppointmentRequest FixtureRequest(Guid patientId, string? symptomsOther = null, bool emergency = false)
    {
        var reason = new ClinicalOptionSnapshot(Guid.Parse("c96bba34-2ae6-49d1-95d5-036c6cbf7111"), "reason name", "Reason");
        var symptomId = emergency ? "c96bba34-2ae6-49d1-95d5-036c6cbf7113" : "c96bba34-2ae6-49d1-95d5-036c6cbf7112";
        var symptom = new ClinicalOptionSnapshot(Guid.Parse(symptomId), "symptom name", "Symptom");
        var empty = new ClinicalSelection([], null);
        return new AppointmentRequest(patientId,
            new VisitDetails(new VisitSelections(new([reason], null), new([symptom], symptomsOther)), 5, null, VisitType.Consultation),
            new ClinicalContext(new ClinicalContextSelections(empty, empty, new AllergyReport(AllergyReportStatus.NoKnownAllergies, empty))),
            new AppointmentPreferences(), TriageConsent.Granted());
    }

    private static TriageOptions FixtureOptions()
    {
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("Fixtures/triage.synthetic.json").Build();
        return configuration.GetSection("Triage").Get<TriageOptions>()!;
    }

    private sealed class SyntheticStore : IAuthRepository, IPatientProfileRepository, IAppointmentRequestRepository,
        ITriageAssessmentRepository, IUnitOfWork, IClinicalInferenceClient
    {
        private readonly UserAccount _account;
        private readonly Patient _patient;
        private readonly AppointmentRequest _request;
        private bool _inTransaction;

        public SyntheticStore(bool emergency = false, string? otherText = null)
        {
            _account = new(new EmailAddress("fixture@example.test"), new PasswordHash("fixture"), UserRole.Patient);
            _patient = new(_account.Id, new PatientDemographics("Synthetic", "Patient", new DateOnly(1990, 1, 1)),
                new ContactInformation(_account.Email, new PhoneNumber("+15555550101"), null));
            _request = FixtureRequest(_patient.Id, otherText, emergency);
            _request.Submit();
            _request.StartValidation();
            _request.RecordValidationOutcome(true);
        }

        public uint LockedVersion { get; init; } = 1;
        public int PredictionCalls { get; private set; }
        public TriageAssessment? Assessment { get; private set; }
        public InferenceResult NextPrediction { get; set; } = new(new("synthetic-model", "fixture-1", 40, 1), null);

        public Task<TriageResponse> ProcessAsync() =>
            new ProcessTriageService(this, this, this, this, this, this, FixtureOptions())
                .ProcessAsync(_account.Id, _request.Id, default);

        public Task<UserAccount?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<UserAccount?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken) => Task.FromResult<UserAccount?>(_account);
        public Task<Patient?> FindByUserAccountIdAsync(Guid accountId, CancellationToken cancellationToken) => Task.FromResult<Patient?>(_patient);
        public void Add(AppointmentRequest request) => throw new NotSupportedException();
        public void Add(TriageAssessment assessment) => Assessment = assessment;
        public Task<IReadOnlyList<AppointmentRequest>> ListOwnedAsync(Guid patientId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AppointmentRequest?> FindOwnedAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
            Task.FromResult<AppointmentRequest?>(_request);
        public Task<uint?> FindOwnedVersionAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
            Task.FromResult<uint?>(_inTransaction ? LockedVersion : 1);
        public Task<AppointmentRequest?> FindOwnedForUpdateAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken)
        {
            Assert.True(_inTransaction);
            return Task.FromResult<AppointmentRequest?>(_request);
        }
        public Task<TriageAssessment?> FindAsync(Guid requestId, bool forUpdate, CancellationToken cancellationToken) => Task.FromResult(Assessment);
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

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (delay) await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            if (request.Method == HttpMethod.Get)
            {
                Assert.Equal("/v1/models", request.RequestUri?.AbsolutePath);
                return Reply(new[] { new { model_id = "synthetic-model", model_version = "fixture-1",
                    contract_version = "1.0", loaded = true, target = "urgency_score" } });
            }

            Assert.Equal("/v1/triage/predict", request.RequestUri?.AbsolutePath);
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(RequestBody);
            return Reply(new { request_id = json.RootElement.GetProperty("request_id").GetGuid(), urgency_score = score,
                model_id = "synthetic-model", model_version = "fixture-1", inference_status = "success", latency_ms = 1.0 });
        }

        private static HttpResponseMessage Reply(object body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json")
        };
    }
}
