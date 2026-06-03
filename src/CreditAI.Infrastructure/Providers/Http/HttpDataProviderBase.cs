using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;

namespace CreditAI.Infrastructure.Providers.Http;

public abstract class HttpDataProviderBase : IDataProvider
{
    private readonly HttpClient _httpClient;
    private readonly IntegrationEndpointOptions _endpoint;
    private readonly ISecretResolver _secrets;
    private readonly ILogger _logger;

    protected HttpDataProviderBase(
        HttpClient httpClient,
        IntegrationEndpointOptions endpoint,
        ISecretResolver secrets,
        ILogger logger)
    {
        _httpClient = httpClient;
        _endpoint = endpoint;
        _secrets = secrets;
        _logger = logger;
    }

    public abstract string ProviderName { get; }

    public virtual bool IsRegulatorySource => false;

    public abstract IReadOnlyList<string> SupportedSegments { get; }

    public async Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!SupportedSegments.Contains(command.Segment, StringComparer.OrdinalIgnoreCase))
        {
            return new ProviderFetchResult(
                command.RequestId,
                ProviderName,
                Success: false,
                Metrics: new Dictionary<string, double>(),
                FailureReason: "Segmento nao suportado.",
                DateTimeOffset.UtcNow);
        }

        try
        {
            await ApplyAuthenticationAsync(ct);
            var path = _endpoint.FetchPathTemplate.Replace("{subjectRef}", Uri.EscapeDataString(command.SubjectRef));
            var uri = new Uri(_httpClient.BaseAddress!, path.TrimStart('/'));

            using var response = await _httpClient.GetAsync(uri, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Provider {Provider} HTTP {Status} requestId={RequestId}",
                    ProviderName,
                    (int)response.StatusCode,
                    command.RequestId);
                return new ProviderFetchResult(
                    command.RequestId,
                    ProviderName,
                    Success: false,
                    new Dictionary<string, double>(),
                    $"HTTP {(int)response.StatusCode}: {body}",
                    DateTimeOffset.UtcNow);
            }

            var metrics = await ParseMetricsAsync(response, command, ct);
            return new ProviderFetchResult(
                command.RequestId,
                ProviderName,
                Success: true,
                metrics,
                null,
                DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Provider {Provider} fetch failed requestId={RequestId}", ProviderName, command.RequestId);
            return new ProviderFetchResult(
                command.RequestId,
                ProviderName,
                Success: false,
                new Dictionary<string, double>(),
                ex.Message,
                DateTimeOffset.UtcNow);
        }
    }

    public async Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await ApplyAuthenticationAsync(ct);
            using var response = await _httpClient.GetAsync(_endpoint.HealthPath.TrimStart('/'), ct);
            sw.Stop();
            return new ProviderHealthDto(
                ProviderName,
                IsRegulatorySource,
                response.IsSuccessStatusCode,
                (int)sw.ElapsedMilliseconds,
                response.IsSuccessStatusCode ? "OK" : $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ProviderHealthDto(ProviderName, IsRegulatorySource, false, (int)sw.ElapsedMilliseconds, ex.Message);
        }
    }

    protected virtual async Task ApplyAuthenticationAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_endpoint.ApiKeySecretName))
            return;

        var apiKey = await _secrets.GetSecretAsync(_endpoint.ApiKeySecretName, ct);
        if (!string.IsNullOrWhiteSpace(apiKey))
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    protected virtual async Task<IReadOnlyDictionary<string, double>> ParseMetricsAsync(
        HttpResponseMessage response,
        DataProviderFetchCommand command,
        CancellationToken ct)
    {
        var dto = await response.Content.ReadFromJsonAsync<Dictionary<string, double>>(cancellationToken: ct);
        return dto ?? new Dictionary<string, double>();
    }
}
