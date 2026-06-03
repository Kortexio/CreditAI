using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface IModelBacktestingService
{
    Task<ModelBacktestReportDto> RunBacktestAsync(RunModelBacktestCommand command, CancellationToken ct);

    Task<IReadOnlyList<ModelBacktestReportDto>> GetReportsAsync(Guid? modelRegistryId, int take, CancellationToken ct);

    Task<ModelBacktestReportDto?> GetLatestPassingReportAsync(string segment, string modelVersion, CancellationToken ct);
}
