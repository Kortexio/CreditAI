using System.Diagnostics;
using System.Net.Http.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Integrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Bde;

/// <summary>
/// Gateway CIRBE via BdE (mTLS). Sem cache — consulta por pedido.
/// </summary>
public sealed class BdeCirbeGateway : ICirbeGateway
{
    private readonly HttpClient _httpClient;
    private readonly IntegrationsOptions _integrations;
    private readonly ILogger<BdeCirbeGateway> _logger;

    public BdeCirbeGateway(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ILogger<BdeCirbeGateway> logger)
    {
        _httpClient = httpClient;
        _integrations = integrations.Value;
        _logger = logger;
    }

    public async Task<CirbeConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var path = _integrations.BdeCirbe.ConsultPathTemplate.Replace("{requestId}", requestId.ToString("N"));
        var uri = new Uri(_httpClient.BaseAddress!, path.TrimStart('/'));

        try
        {
            using var response = await _httpClient.GetAsync(uri, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new CirbeConsultationUnavailableException(
                    requestId,
                    $"BdE CIRBE consulta HTTP {(int)response.StatusCode}: {body}");
            }

            var dto = await response.Content.ReadFromJsonAsync<BdeCirbeConsultDto>(cancellationToken: ct);
            if (dto is null)
                throw new CirbeConsultationUnavailableException(requestId, "Resposta BdE CIRBE vazia.");

            _logger.LogInformation(
                "CIRBE BdE consultado requestId={RequestId} contracts={Contracts} incidents={Incidents}",
                requestId,
                dto.ActiveContracts,
                dto.HasActiveIncidents);

            return new CirbeConsultationResult(
                requestId,
                dto.HasActiveIncidents,
                dto.ActiveContracts,
                DateTimeOffset.UtcNow,
                "CIRBE-BDE");
        }
        catch (CirbeConsultationUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CirbeConsultationUnavailableException(requestId, "Falha na consulta CIRBE BdE.", ex);
        }
    }

    public async Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var sw = Stopwatch.StartNew();
        try
        {
            var healthPath = _integrations.Cirbe.HealthPath.TrimStart('/');
            using var response = await _httpClient.GetAsync(healthPath, ct);
            sw.Stop();
            return new ProviderHealthDto(
                "CIRBE-BDE",
                IsRegulatorySource: true,
                Healthy: response.IsSuccessStatusCode,
                (int)sw.ElapsedMilliseconds,
                response.IsSuccessStatusCode ? "BdE CIRBE disponivel" : $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ProviderHealthDto("CIRBE-BDE", true, false, (int)sw.ElapsedMilliseconds, ex.Message);
        }
    }

    private sealed record BdeCirbeConsultDto(bool HasActiveIncidents, int ActiveContracts);
}
