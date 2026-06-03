using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Bpnet;

/// <summary>
/// Gateway CRC via BPnet (mTLS). Sem cache — consulta por pedido (regime BdP).
/// </summary>
public sealed class BpnetCrcGateway : ICrcGateway
{
    private readonly HttpClient _httpClient;
    private readonly IntegrationsOptions _integrations;
    private readonly ILogger<BpnetCrcGateway> _logger;

    public BpnetCrcGateway(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ILogger<BpnetCrcGateway> logger)
    {
        _httpClient = httpClient;
        _integrations = integrations.Value;
        _logger = logger;
    }

    public async Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var path = _integrations.Bpnet.ConsultPathTemplate.Replace("{requestId}", requestId.ToString("N"));
        var uri = new Uri(_httpClient.BaseAddress!, path.TrimStart('/'));

        try
        {
            using var response = await _httpClient.GetAsync(uri, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new CrcConsultationUnavailableException(
                    requestId,
                    $"BPnet CRC consulta HTTP {(int)response.StatusCode}: {body}");
            }

            var dto = await response.Content.ReadFromJsonAsync<BpnetCrcConsultDto>(cancellationToken: ct);
            if (dto is null)
                throw new CrcConsultationUnavailableException(requestId, "Resposta BPnet CRC vazia.");

            _logger.LogInformation(
                "CRC BPnet consultado requestId={RequestId} contracts={Contracts} incidents={Incidents}",
                requestId,
                dto.ActiveContracts,
                dto.HasActiveIncidents);

            return new CrcConsultationResult(
                requestId,
                dto.HasActiveIncidents,
                dto.ActiveContracts,
                DateTimeOffset.UtcNow,
                "CRC-BPNET");
        }
        catch (CrcConsultationUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CrcConsultationUnavailableException(requestId, "Falha na consulta CRC BPnet.", ex);
        }
    }

    public async Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (command.ReportYear < 2000 || command.ReportMonth is < 1 or > 12)
            throw new InvalidOperationException("Período de reporte CRC inválido.");

        var payload = new
        {
            command.ReportYear,
            command.ReportMonth,
            Entries = command.Entries.Select(e => new { e.RequestId, e.ExposureAmount }).ToList()
        };

        using var response = await _httpClient.PostAsJsonAsync(
            _integrations.Bpnet.MonthlyReportPath.TrimStart('/'),
            payload,
            ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"BPnet reporte mensal falhou HTTP {(int)response.StatusCode}: {body}");
        }

        var result = await response.Content.ReadFromJsonAsync<BpnetMonthlyReportDto>(cancellationToken: ct);
        return new CrcMonthlyReportResult(
            result?.SubmissionReference ?? $"CRC-RPT-{command.ReportYear:D4}{command.ReportMonth:D2}",
            DateTimeOffset.UtcNow,
            command.Entries.Count);
    }

    public async Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var sw = Stopwatch.StartNew();
        try
        {
            var healthPath = _integrations.Crc.HealthPath.TrimStart('/');
            using var response = await _httpClient.GetAsync(healthPath, ct);
            sw.Stop();
            return new ProviderHealthDto(
                "CRC-BPNET",
                IsRegulatorySource: true,
                Healthy: response.IsSuccessStatusCode,
                (int)sw.ElapsedMilliseconds,
                response.IsSuccessStatusCode ? "BPnet disponivel" : $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ProviderHealthDto("CRC-BPNET", true, false, (int)sw.ElapsedMilliseconds, ex.Message);
        }
    }

    private sealed record BpnetCrcConsultDto(bool HasActiveIncidents, int ActiveContracts);

    private sealed record BpnetMonthlyReportDto(string SubmissionReference);
}
