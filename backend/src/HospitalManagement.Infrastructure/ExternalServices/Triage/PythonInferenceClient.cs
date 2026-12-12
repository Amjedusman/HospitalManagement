using System.Net.Http.Json;
using System.Text.Json;
using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HospitalManagement.Infrastructure.ExternalServices.Triage;

internal sealed class PythonInferenceClient(
    HttpClient client, IOptions<PythonInferenceOptions> settings, ILogger<PythonInferenceClient> logger)
    : IClinicalInferenceClient
{
    private static readonly JsonSerializerOptions ContractJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<InferenceResult> PredictAsync(InferenceRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PythonInferenceOptions options;
        try
        {
            options = settings.Value;
        }
        catch (InvalidOperationException)
        {
            return Failure("inference_configuration_invalid");
        }

        if (options.TimeoutSeconds is <= 0 or > 4_294_967 || !Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https") || baseUri.UserInfo.Length != 0 ||
            baseUri.Query.Length != 0 || baseUri.Fragment.Length != 0)
            return Failure("inference_configuration_invalid");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
        var sent = false;
        try
        {
            using var modelRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, "/v1/models"));
            using var models = await client.SendAsync(modelRequest, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!models.IsSuccessStatusCode) return HttpFailure((int)models.StatusCode, sent);

            var advertised = await models.Content.ReadFromJsonAsync<PythonModelInfo[]>(ContractJson, timeout.Token);
            var model = advertised?.FirstOrDefault(item => item is not null && item.ModelId == request.ExpectedModelId &&
                item.ModelVersion == request.ExpectedModelVersion && item.ContractVersion == request.ContractVersion &&
                item.Target == "urgency_score");
            if (model is null) return Failure("model_version_unreviewed");
            if (!model.Loaded) return Failure("inference_model_not_ready", retryable: true);

            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, "/v1/triage/predict"))
            {
                Content = JsonContent.Create(
                    new PythonInferenceRequest(request.RequestId, request.ContractVersion, request.Features), options: ContractJson)
            };
            sent = true;
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode) return HttpFailure((int)response.StatusCode, sent);

            var result = await response.Content.ReadFromJsonAsync<PythonInferenceResponse>(ContractJson, timeout.Token);
            if (result is null || result.RequestId != request.RequestId || result.InferenceStatus != "success" ||
                string.IsNullOrWhiteSpace(result.ModelId) || string.IsNullOrWhiteSpace(result.ModelVersion) ||
                result.UrgencyScore is not { } score || !double.IsFinite(score) || score is < 0 or > 100 ||
                result.LatencyMs is not { } latency || !double.IsFinite(latency) || latency < 0)
                return Failure("inference_invalid_response", sent: sent);

            return new(new(result.ModelId, result.ModelVersion, score, latency), null, RequestSent: true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && timeout.IsCancellationRequested)
        {
            return Failure("inference_timeout", retryable: true, sent: sent);
        }
        catch (HttpRequestException)
        {
            return Failure("inference_network_error", retryable: true, sent: sent);
        }
        catch (IOException)
        {
            return Failure("inference_network_error", retryable: true, sent: sent);
        }
        catch (JsonException)
        {
            return Failure("inference_invalid_response", sent: sent);
        }
        catch (NotSupportedException)
        {
            return Failure("inference_invalid_response", sent: sent);
        }
    }

    private InferenceResult HttpFailure(int status, bool sent) =>
        Failure("inference_http_error", status is 408 or 429 or >= 500, status, sent);

    private InferenceResult Failure(string code, bool retryable = false, int? status = null, bool sent = false)
    {
        logger.LogWarning("Triage inference failed with {FailureCode} and HTTP status {HttpStatus}.", code, status);
        return new(null, code, retryable, sent);
    }
}
