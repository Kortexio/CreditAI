using System.Net.Http.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Aml;

public interface IWorldCheckScreeningClient
{
    Task<WorldCheckScreeningResponse> ScreenAsync(WorldCheckScreeningRequest request, CancellationToken ct);
}

public sealed record WorldCheckScreeningRequest(
    Guid RequestId,
    string ApplicantType,
    string Segment,
    string Purpose);

public sealed record WorldCheckScreeningResponse(
    bool SanctionsHit,
    bool PepFlag,
    string ProviderReference);

/// <summary>Cliente HTTP World-Check (LSEG). Modo Production apenas.</summary>
public sealed class WorldCheckScreeningClient : IWorldCheckScreeningClient
{
    private readonly HttpClient _httpClient;
    private readonly IntegrationEndpointOptions _endpoint;
    private readonly ISecretResolver _secrets;
    private readonly ILogger<WorldCheckScreeningClient> _logger;

    public WorldCheckScreeningClient(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<WorldCheckScreeningClient> logger)
    {
        _httpClient = httpClient;
        _endpoint = integrations.Value.WorldCheck;
        _secrets = secrets;
        _logger = logger;
    }

    public async Task<WorldCheckScreeningResponse> ScreenAsync(WorldCheckScreeningRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_endpoint.ApiKeySecretName))
        {
            var apiKey = await _secrets.GetSecretAsync(_endpoint.ApiKeySecretName, ct);
            if (!string.IsNullOrWhiteSpace(apiKey))
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        }

        var path = _endpoint.FetchPathTemplate
            .Replace("{subjectRef}", request.RequestId.ToString("N"));
        using var response = await _httpClient.PostAsJsonAsync(path.TrimStart('/'), request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("World-Check HTTP {Status} requestId={RequestId}", (int)response.StatusCode, request.RequestId);
            return new WorldCheckScreeningResponse(false, false, $"WC-ERR-{(int)response.StatusCode}");
        }

        var dto = await response.Content.ReadFromJsonAsync<WorldCheckApiDto>(cancellationToken: ct);
        return new WorldCheckScreeningResponse(
            dto?.SanctionsHit ?? false,
            dto?.PepFlag ?? false,
            dto?.Reference ?? $"WC-{request.RequestId:N}"[..24]);
    }

    private sealed record WorldCheckApiDto(bool SanctionsHit, bool PepFlag, string? Reference);
}

public sealed class StubWorldCheckScreeningClient : IWorldCheckScreeningClient
{
    public Task<WorldCheckScreeningResponse> ScreenAsync(WorldCheckScreeningRequest request, CancellationToken ct)
    {
        if (request.Purpose.Contains("WORLD-CHECK-UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new WorldCheckScreeningResponse(
                false,
                false,
                "WC-ERR-503"));
        }

        var sanctions = request.Purpose.Contains(AmlScreeningMarkers.SanctionsTest, StringComparison.OrdinalIgnoreCase);
        var pep = request.Purpose.Contains(AmlScreeningMarkers.PepTest, StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(new WorldCheckScreeningResponse(sanctions, pep, $"WC-STUB-{request.RequestId:N}"[..24]));
    }
}
